using System.Globalization;
using System.Xml.Linq;
using OtticaNET11.Shared.Features.Clienti;
using OtticaNET11.Shared.Features.Contabilita;

namespace OtticaNET11.Api.Features.Contabilita;

public static class FatturaXmlGenerator
{
    private static readonly XNamespace Ns = "http://agenziaentrate.gov.it";

    public static string GeneraXmlFatturaPa(
        ImpostazioniCentroDto centro,
        ClienteDto cliente,
        DocumentoFiscaleDto doc,
        string? pivaCliente,
        string? codiceSdi,
        string? pecCliente)
    {
        var formatoTrasmissione = !string.IsNullOrWhiteSpace(codiceSdi) && codiceSdi.Trim().Length == 6 ? "FPA12" : "FPR12";
        var destSdi = string.IsNullOrWhiteSpace(codiceSdi) ? "0000000" : codiceSdi.Trim().ToUpperInvariant();
        var progressivoInvio = $"{doc.Anno % 100:00}{doc.Numero:00000}";

        var trasmissione = new XElement("DatiTrasmissione",
            new XElement("IdTrasmittente",
                new XElement("IdPaese", "IT"),
                new XElement("IdCodice", string.IsNullOrWhiteSpace(centro.CodiceFiscale) ? centro.PartitaIva : centro.CodiceFiscale)),
            new XElement("ProgressivoInvio", progressivoInvio),
            new XElement("FormatoTrasmissione", formatoTrasmissione),
            new XElement("CodiceDestinatario", destSdi));

        if (destSdi == "0000000" && !string.IsNullOrWhiteSpace(pecCliente))
            trasmissione.Add(new XElement("PECDestinatario", pecCliente.Trim()));

        var cedente = new XElement("CedentePrestatore",
            new XElement("DatiAnagrafici",
                new XElement("IdFiscaleIVA",
                    new XElement("IdPaese", "IT"),
                    new XElement("IdCodice", centro.PartitaIva)),
                !string.IsNullOrWhiteSpace(centro.CodiceFiscale) ? new XElement("CodiceFiscale", centro.CodiceFiscale) : null,
                new XElement("Anagrafica", new XElement("Denominazione", centro.RagioneSociale)),
                new XElement("RegimeFiscale", centro.RegimeFiscale)),
            new XElement("Sede",
                new XElement("Indirizzo", string.IsNullOrWhiteSpace(centro.Indirizzo) ? "Via Sede" : centro.Indirizzo),
                new XElement("CAP", centro.Cap),
                new XElement("Comune", centro.Comune),
                new XElement("Provincia", centro.Provincia),
                new XElement("Nazione", "IT")));

        var anagCliente = new XElement("DatiAnagrafici");
        if (!string.IsNullOrWhiteSpace(pivaCliente))
            anagCliente.Add(new XElement("IdFiscaleIVA", new XElement("IdPaese", "IT"), new XElement("IdCodice", pivaCliente.Trim())));
        if (!string.IsNullOrWhiteSpace(cliente.Codfis))
            anagCliente.Add(new XElement("CodiceFiscale", cliente.Codfis.Trim().ToUpperInvariant()));
        anagCliente.Add(new XElement("Anagrafica",
            new XElement("Nome", cliente.Nome),
            new XElement("Cognome", cliente.Cognome)));

        var cessionario = new XElement("CessionarioCommittente",
            anagCliente,
            new XElement("Sede",
                new XElement("Indirizzo", string.IsNullOrWhiteSpace(cliente.Indirizzo) ? "Via Cliente" : cliente.Indirizzo),
                new XElement("CAP", string.IsNullOrWhiteSpace(cliente.Cap) ? "00000" : cliente.Cap),
                new XElement("Comune", string.IsNullOrWhiteSpace(cliente.Citta) ? "Comune" : cliente.Citta),
                !string.IsNullOrWhiteSpace(cliente.Prov) ? new XElement("Provincia", cliente.Prov.ToUpperInvariant()) : null,
                new XElement("Nazione", "IT")));

        var tipoDocPa = doc.TipoDocumento == "NOTA_CREDITO" ? "TD04" : "TD01";
        var datiGenerali = new XElement("DatiGenerali",
            new XElement("DatiGeneraliDocumento",
                new XElement("TipoDocumento", tipoDocPa),
                new XElement("Divisa", "EUR"),
                new XElement("Data", doc.DataEmissione.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                new XElement("Numero", $"{doc.Numero}/{doc.Anno}"),
                new XElement("ImportoTotaleDocumento", Fmt(doc.TotaleDocumento))));

        var datiBeni = new XElement("DatiBeniServizi",
            doc.Righe.Select(r =>
            {
                var linea = new XElement("DettaglioLinee",
                    new XElement("NumeroLinea", r.NumeroLinea),
                    new XElement("Descrizione", r.Descrizione),
                    new XElement("Quantita", Fmt(r.Quantita)),
                    new XElement("PrezzoUnitario", Fmt(r.PrezzoUnitario)),
                    new XElement("PrezzoTotale", Fmt(r.TotaleRiga)),
                    new XElement("AliquotaIVA", Fmt(r.AliquotaIva)));
                if (!string.IsNullOrWhiteSpace(r.NaturaIva))
                    linea.Add(new XElement("Natura", r.NaturaIva));
                return linea;
            }),
            doc.Righe.GroupBy(r => new { r.AliquotaIva, r.NaturaIva }).Select(g =>
            {
                var imp = g.Sum(x => x.TotaleRiga);
                var iva = Math.Round(imp * g.Key.AliquotaIva / 100m, 2, MidpointRounding.AwayFromZero);
                var riep = new XElement("DatiRiepilogo",
                    new XElement("AliquotaIVA", Fmt(g.Key.AliquotaIva)));
                if (!string.IsNullOrWhiteSpace(g.Key.NaturaIva))
                    riep.Add(new XElement("Natura", g.Key.NaturaIva));
                riep.Add(
                    new XElement("ImponibileImporto", Fmt(imp)),
                    new XElement("Imposta", Fmt(iva)),
                    new XElement("EsigibilitaIVA", "I"));
                return riep;
            }));

        var pagamento = new XElement("DatiPagamento",
            new XElement("CondizioniPagamento", "TP02"),
            new XElement("DettaglioPagamento",
                new XElement("ModalitaPagamento", doc.MetodoPagamento),
                new XElement("ImportoPagamento", Fmt(doc.TotaleDocumento)),
                !string.IsNullOrWhiteSpace(centro.Iban) ? new XElement("IBAN", centro.Iban.Replace(" ", "", StringComparison.Ordinal)) : null));

        var root = new XElement(Ns + "FatturaElettronica",
            new XAttribute("versione", formatoTrasmissione),
            new XAttribute(XNamespace.Xmlns + "p", Ns.NamespaceName),
            new XElement("FatturaElettronicaHeader", trasmissione, cedente, cessionario),
            new XElement("FatturaElettronicaBody", datiGenerali, datiBeni, pagamento));

        return new XDocument(new XDeclaration("1.0", "UTF-8", null), root).ToString();
    }

    private static string Fmt(decimal val) => val.ToString("0.00", CultureInfo.InvariantCulture);
}
