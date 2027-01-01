using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Xml.Linq;
using OtticaNET11.Shared.Features.Clienti;
using OtticaNET11.Shared.Features.Contabilita;

namespace OtticaNET11.Api.Features.Contabilita;

public static class TesseraSanitariaService
{
    public static string GeneraXml730(ImpostazioniCentroDto centro, ClienteDto cliente, DocumentoFiscaleDto doc) =>
        GeneraXmlLotto730(centro, [(cliente, doc)]);

    public static string GeneraXmlLotto730(ImpostazioniCentroDto centro, IReadOnlyList<(ClienteDto Cliente, DocumentoFiscaleDto Doc)> elementi)
    {
        var isCollaudo = IsCollaudo(centro);
        var pincodeCifrato = CifraConSanitelCf(centro.StsPincode ?? "", isCollaudo);

        var root = new XElement("precompilata",
            new XElement("proprietario",
                new XElement("codiceRegione", centro.StsCodiceRegione ?? "070"),
                new XElement("codiceAsl", centro.StsCodiceAsl ?? "501"),
                new XElement("codiceSSA", centro.StsCodiceSsa ?? "000000"),
                new XElement("cfProprietario", centro.CodiceFiscale)),
            elementi.Select(item =>
            {
                var (cliente, doc) = item;
                var cfCittadino = (cliente.Codfis ?? "").Trim().ToUpperInvariant();
                var cfCifrato = CifraConSanitelCf(cfCittadino, isCollaudo);

                return new XElement("documentoSpesa",
                    new XElement("idSpesa",
                        new XElement("pIva", centro.PartitaIva),
                        new XElement("dataEmissione", doc.DataEmissione.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                        new XElement("numDocumentoFiscale",
                            new XElement("dispositivo", "1"),
                            new XElement("numDocumento", $"{doc.Numero}/{doc.Anno}"))),
                    new XElement("dataPagamento", doc.DataEmissione.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                    new XElement("flagPagamentoAnticipato", "0"),
                    new XElement("flagOperazione", doc.TipoDocumento == "NOTA_CREDITO" ? "R" : "I"),
                    new XElement("cfCittadino", cfCifrato),
                    new XElement("pagamentoTracciato", doc.PagatoTracciabile ? "SI" : "NO"),
                    new XElement("tipoDocumento", "F"),
                    new XElement("flagOpposizione", doc.OpposizioneTs ? "1" : "0"),
                    doc.Righe.Select(r =>
                    {
                        var lordo = Math.Round(r.TotaleRiga * (1 + r.AliquotaIva / 100m), 2, MidpointRounding.AwayFromZero);
                        var voce = new XElement("voceSpesa",
                            new XElement("tipoSpesa", r.CodiceSpesaTs),
                            new XElement("importo", lordo.ToString("0.00", CultureInfo.InvariantCulture)),
                            new XElement("aliquotaIVA", r.AliquotaIva.ToString("0.00", CultureInfo.InvariantCulture)));
                        if (!string.IsNullOrWhiteSpace(r.NaturaIva))
                            voce.Add(new XElement("naturaIVA", r.NaturaIva));
                        return voce;
                    }));
            }),
            new XElement("pincodeInvianteCifrato", pincodeCifrato));

        return new XDocument(new XDeclaration("1.0", "UTF-8", null), root).ToString();
    }

    public static bool IsCollaudo(ImpostazioniCentroDto centro) =>
        !string.Equals(centro.StsAmbiente, "PRODUZIONE", StringComparison.OrdinalIgnoreCase);

    public static string CifraConSanitelCf(string testoInChiaro, bool isCollaudo)
    {
        if (string.IsNullOrWhiteSpace(testoInChiaro))
            return "";

        var fileName = isCollaudo ? "SanitelCF_collaudo.cer" : "SanitelCF.cer";
        var certPath = Path.Combine(AppContext.BaseDirectory, "certs", fileName);
        if (!File.Exists(certPath))
            return testoInChiaro;

        using var cert = X509CertificateLoader.LoadCertificateFromFile(certPath);
        using var rsa = cert.GetRSAPublicKey();
        if (rsa is null)
            return testoInChiaro;

        var cifrato = rsa.Encrypt(Encoding.UTF8.GetBytes(testoInChiaro), RSAEncryptionPadding.Pkcs1);
        return Convert.ToBase64String(cifrato);
    }
}
