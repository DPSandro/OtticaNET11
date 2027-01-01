using System.IO.Compression;
using System.Net.Http.Headers;
using System.Text;
using System.Xml.Linq;
using OtticaNET11.Shared.Features.Contabilita;

namespace OtticaNET11.Api.Features.Contabilita;

public static class TesseraSanitariaSoapClient
{
    private const string UrlInvioCollaudo = "https://finanze.it";
    private const string UrlInvioProduzione = "https://finanze.it";
    private const string UrlEsitoCollaudo = "https://finanze.it";
    private const string UrlEsitoProduzione = "https://finanze.it";

    public static async Task<(bool Ok, string Codice, string Descrizione, string? Protocollo)> InviaZipSoapAsync(
        HttpClient http,
        ImpostazioniCentroDto centro,
        string nomeFileXml,
        string xmlContenuto,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(centro.StsUsername) || string.IsNullOrWhiteSpace(centro.StsPassword))
            return (false, "CFG_MANCANTE", "Credenziali STS (Username/Password) mancanti nelle Impostazioni Fiscali.", null);

        var isCollaudo = TesseraSanitariaService.IsCollaudo(centro);
        var url = isCollaudo ? UrlInvioCollaudo : UrlInvioProduzione;
        var pincodeCifrato = TesseraSanitariaService.CifraConSanitelCf(centro.StsPincode ?? "", isCollaudo);
        var zipBase64 = CreaZipBase64(nomeFileXml, xmlContenuto);
        var nomeZip = Path.ChangeExtension(nomeFileXml, ".zip");

        var soap = $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <soapenv:Envelope xmlns:soapenv="http://xmlsoap.org" xmlns:inv="http://finanze.it">
               <soapenv:Header/>
               <soapenv:Body>
                  <inv:inviaFileMtom>
                     <nomeFileAllegato>{nomeZip}</nomeFileAllegato>
                     <pincodeInvianteCifrato>{pincodeCifrato}</pincodeInvianteCifrato>
                     <datiProprietario>
                        <codiceRegione>{centro.StsCodiceRegione}</codiceRegione>
                        <codiceAsl>{centro.StsCodiceAsl}</codiceAsl>
                        <codiceSSA>{centro.StsCodiceSsa}</codiceSSA>
                        <cfProprietario>{centro.CodiceFiscale}</cfProprietario>
                     </datiProprietario>
                     <documento>{zipBase64}</documento>
                  </inv:inviaFileMtom>
               </soapenv:Body>
            </soapenv:Envelope>
            """;

        var body = await PostSoapAsync(http, url, centro, soap, ct);
        var xdoc = XDocument.Parse(body);
        var cod = xdoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "codiceEsito")?.Value ?? "ERR";
        var desc = xdoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "descrizioneEsito")?.Value ?? "Risposta MEF non riconosciuta";
        var prot = xdoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "protocollo")?.Value;

        return (cod == "000", cod, desc, prot);
    }

    public static async Task<(bool Accettato, string Stato, string Descrizione, string? RicevutaPdfBase64)> RichiediEsitoAsync(
        HttpClient http,
        ImpostazioniCentroDto centro,
        string protocollo,
        CancellationToken ct)
    {
        var isCollaudo = TesseraSanitariaService.IsCollaudo(centro);
        var url = isCollaudo ? UrlEsitoCollaudo : UrlEsitoProduzione;
        var pincodeCifrato = TesseraSanitariaService.CifraConSanitelCf(centro.StsPincode ?? "", isCollaudo);

        var soap = $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <soapenv:Envelope xmlns:soapenv="http://xmlsoap.org" xmlns:esi="http://finanze.it">
               <soapenv:Header/>
               <soapenv:Body>
                  <esi:esitoInvioDatiSpesa730>
                     <datiInput>
                        <pinCode>{pincodeCifrato}</pinCode>
                        <protocollo>{protocollo}</protocollo>
                     </datiInput>
                  </esi:esitoInvioDatiSpesa730>
               </soapenv:Body>
            </soapenv:Envelope>
            """;

        var body = await PostSoapAsync(http, url, centro, soap, ct);
        var xdoc = XDocument.Parse(body);
        var cod = xdoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "codiceEsito")?.Value ?? "";
        var desc = xdoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "descrizioneEsito")?.Value ?? "";
        var pdf = xdoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "ricevutaPdf")?.Value;

        var stato = cod == "E000" ? "ACCETTATO_730" : (cod == "E001" ? "SCARTATO_730" : "IN_ELABORAZIONE");
        return (cod == "E000", stato, $"{cod}: {desc}", pdf);
    }

    private static async Task<string> PostSoapAsync(HttpClient http, string url, ImpostazioniCentroDto centro, string xmlSoap, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{centro.StsUsername}:{centro.StsPassword}"));
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", auth);
        req.Headers.Add("SOAPAction", "\"\"");
        req.Content = new StringContent(xmlSoap, Encoding.UTF8, "text/xml");

        using var res = await http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadAsStringAsync(ct);
    }

    private static string CreaZipBase64(string nomeFileXml, string contenutoXml)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = zip.CreateEntry(nomeFileXml, CompressionLevel.Optimal);
            using var stream = entry.Open();
            var bytes = Encoding.UTF8.GetBytes(contenutoXml);
            stream.Write(bytes, 0, bytes.Length);
        }
        return Convert.ToBase64String(ms.ToArray());
    }
}
