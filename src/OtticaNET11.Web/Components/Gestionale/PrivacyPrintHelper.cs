using System.Globalization;
using System.Net;
using OtticaNET11.Shared.Features.Clienti;

namespace OtticaNET11.Web.Components.Gestionale;

public static class PrivacyPrintHelper
{
    private const string CssStampa = """
        <style>
            body { font-family: Arial, sans-serif; font-size: 11px; line-height: 1.4; margin: 24px; color: #111; }
            h2 { font-size: 15px; border-bottom: 2px solid #1b365d; padding-bottom: 4px; }
            .box { border: 1px solid #555; padding: 8px; margin: 8px 0; }
            .firme { display: flex; justify-content: space-between; margin-top: 32px; }
        </style>
        """;

    public static string GeneraHtmlInformativa(ClienteDto c, bool isMinorenne, string? genitore, string? cfGenitore)
    {
        var nomeCompleto = WebUtility.HtmlEncode($"{c.Cognome} {c.Nome}");
        var cf = WebUtility.HtmlEncode(c.Codfis ?? "____________________");
        var indirizzo = WebUtility.HtmlEncode($"{c.Indirizzo} — {c.Cap} {c.Citta} ({c.Prov})");
        var natoIl = c.Datanasc?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "__/__/____";
        var oggi = DateTime.Today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        var bloccoMinore = isMinorenne
            ? $"<p style='background:#fffbeb;border:1px solid #d97706;padding:6px'><strong>INTERESSATO MINORENNE:</strong> Il consenso è prestato da <strong>{WebUtility.HtmlEncode(genitore ?? "__________________________")}</strong> (CF: {WebUtility.HtmlEncode(cfGenitore ?? "________________")}) in qualità di esercente la responsabilità genitoriale.</p>"
            : "";

        return $"""
        <html><head><title>Informativa Privacy Sanitaria - {nomeCompleto}</title>
        {CssStampa}
        </head><body>
        <h2>INFORMATIVA SUL TRATTAMENTO DEI DATI PERSONALI E SANITARI (ART. 13 e 9 REG. UE 2016/679)</h2>
        <p><strong>Titolare del Trattamento:</strong> Centro Ottico — Archivio Locale OtticaNET 11 (Ameglia / SP).</p>
        <div class="box">
            <strong>Dati dell'Interessato (ID #{c.Codcli}):</strong> {nomeCompleto} — Nato il {natoIl} — CF: {cf}<br/>
            <strong>Residenza:</strong> {indirizzo} — Tel/Cell: {WebUtility.HtmlEncode(c.Cel ?? c.Tel ?? "")}
        </div>
        {bloccoMinore}
        <p><strong>1. Finalità Sanitarie e Dispositivi Medici su Misura (Art. 9.2.h GDPR):</strong> I dati anagrafici e particolari (relativi alla salute visiva, refrazioni, cheratometrie, prescrizioni ottiche e contattologiche) sono trattati esclusivamente in locale per l'esame optometrico, la fornitura di dispositivi medici su misura (Reg. UE 2017/745 MDR) e gli adempimenti fiscali/Sistema Tessera Sanitaria.</p>
        <p><strong>2. Conservazione e Sicurezza (Art. 32 GDPR):</strong> I dati sono conservati su server locale protetto da controllo accessi per ruolo e cifratura. La documentazione tecnica dei dispositivi medici su misura è conservata per <strong>10 anni</strong> per obbligo di legge (MDR 2017/745).</p>
        <p><strong>3. Diritti dell'Interessato (Artt. 15-22 GDPR):</strong> L'interessato può chiedere in ogni momento accesso, rettifica, portabilità (export) o limitazione del trattamento rivolgendosi al Titolare.</p>
        <div class="box">
            <p>[ &nbsp; ] <strong>Dichiaro di aver ricevuto e compreso l'Informativa Sanitaria (Art. 13/9 GDPR — Ver. GDPR-SAN-2026.1)</strong></p>
            <p>[ &nbsp; ] <strong>ACCONSENTO</strong> &nbsp;&nbsp; [ &nbsp; ] <strong>NON ACCONSENTO</strong> all'invio di richiami periodici per controllo visivo e manutenzione lenti.</p>
            <p>[ &nbsp; ] <strong>ACCONSENTO</strong> &nbsp;&nbsp; [ &nbsp; ] <strong>NON ACCONSENTO</strong> all'invio di comunicazioni promozionali.</p>
        </div>
        <div class="firme">
            <div>Luogo e Data: Ameglia, {oggi}</div>
            <div>Firma leggibile dell'Interessato (o Genitore/Tutore):<br/><br/>________________________________________</div>
        </div>
        </body></html>
        """;
    }
}
