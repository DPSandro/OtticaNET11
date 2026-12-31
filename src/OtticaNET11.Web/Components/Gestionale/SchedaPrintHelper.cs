using System.Globalization;
using System.Net;
using OtticaNET11.Shared.Features.Clienti;
using OtticaNET11.Shared.Features.Lenti;
using OtticaNET11.Shared.Features.Occhiali;

namespace OtticaNET11.Web.Components.Gestionale;

public static class SchedaPrintHelper
{
    private const string CssScheda = """
        <style>
            body { font-family: Arial, sans-serif; font-size: 11px; color: #111; margin: 18px; }
            .header { display: flex; justify-content: space-between; border-bottom: 2px solid #1b365d; padding-bottom: 6px; margin-bottom: 10px; }
            .title { font-size: 15px; font-weight: bold; color: #1b365d; }
            .box { border: 1px solid #444; padding: 6px 8px; margin-bottom: 8px; }
            table { width: 100%; border-collapse: collapse; margin-top: 4px; margin-bottom: 8px; }
            th, td { border: 1px solid #555; padding: 4px 6px; text-align: center; }
            th { background: #e2e8f0; font-weight: bold; }
            .left { text-align: left; }
            .note { min-height: 36px; white-space: pre-wrap; }
        </style>
        """;

    private static string E(string? s) => WebUtility.HtmlEncode(s ?? "");

    public static string GeneraHtmlOcchiale(ClienteDto c, OcchialeDto o)
    {
        var dataSk = o.Ocdatask.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        var natoIl = c.Datanasc?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "";

        return $"""
        <html><head><title>Busta Lavoro Occhiale #{o.Ocnsk} - {E(c.Cognome)} {E(c.Nome)}</title>
        {CssScheda}
        </head><body>
        <div class="header">
            <div><div class="title">BUSTA DI LAVORO / PROMEMORIA PRESCRIZIONE OCCHIALI</div><div>Centro Ottico — OtticaNET 11 (Ameglia / SP)</div></div>
            <div style="text-align:right"><strong>Scheda #{o.Ocnsk}</strong><br/>Data: {dataSk}</div>
        </div>
        <div class="box">
            <strong>Cliente (ID #{c.Codcli}):</strong> {E(c.Cognome)} {E(c.Nome)} &nbsp;|&nbsp; <strong>Nato il:</strong> {natoIl} &nbsp;|&nbsp; <strong>Tel/Cell:</strong> {E(c.Cel ?? c.Tel)}
        </div>

        <strong>USO LONTANO — Dominanza: {E(o.Ocrldom ?? "N")}</strong>
        <table>
            <tr><th>Occhio</th><th>Sf</th><th>Cil</th><th>Asse</th><th>Add</th><th>DP</th><th>Alt. H</th><th>Visus</th></tr>
            <tr><td><strong>Destro (OD)</strong></td><td>{E(o.Ocrlodsph)}</td><td>{E(o.Ocrlodcyl)}</td><td>{E(o.Ocrlodax)}</td><td>{E(o.Ocrlodadd)}</td><td>{E(o.Ocrloddp)}</td><td>{E(o.Ocrllenh)}</td><td>{E(o.Ocrlodvs)}</td></tr>
            <tr><td><strong>Sinistro (OS)</strong></td><td>{E(o.Ocrlossph)}</td><td>{E(o.Ocrloscyl)}</td><td>{E(o.Ocrlosax)}</td><td>{E(o.Ocrlosadd)}</td><td>{E(o.Ocrlosdp)}</td><td>-</td><td>{E(o.Ocrlosvs)}</td></tr>
        </table>
        <div class="box">
            <strong>Montatura Lont.:</strong> {E(o.Ocrlmntmrc)} {E(o.Ocrlmntmod)} Col. {E(o.Ocrlmntcol)} Cal. {E(o.Ocrlmntcal)}<br/>
            <strong>Lenti Lont.:</strong> {E(o.Ocrllenmrc)} {E(o.Ocrllenmod)} Col. {E(o.Ocrllencol)} Diam. {E(o.Ocrllendia)} Tratt. {E(o.Ocrllentrat)} Lav. {E(o.Ocrllenlav)}
            <div class="note"><strong>Note Lontano:</strong> {E(o.Oclnote)}</div>
        </div>

        <strong>USO VICINO</strong>
        <table>
            <tr><th>Occhio</th><th>Sf</th><th>Cil</th><th>Asse</th><th>Add</th><th>DP</th><th>Alt. H</th></tr>
            <tr><td><strong>Destro (OD)</strong></td><td>{E(o.Ocrvodsph)}</td><td>{E(o.Ocrvodcyl)}</td><td>{E(o.Ocrvodax)}</td><td>{E(o.Ocrvodadd)}</td><td>{E(o.Ocrvoddp)}</td><td>{E(o.Ocrvlenh)}</td></tr>
            <tr><td><strong>Sinistro (OS)</strong></td><td>{E(o.Ocrvossph)}</td><td>{E(o.Ocrvoscyl)}</td><td>{E(o.Ocrvosax)}</td><td>{E(o.Ocrvosadd)}</td><td>{E(o.Ocrvosdp)}</td><td>-</td></tr>
        </table>
        <div class="box">
            <strong>Montatura Vic.:</strong> {E(o.Ocrvmntmrc)} {E(o.Ocrvmntmod)} Col. {E(o.Ocrvmntcol)} Cal. {E(o.Ocrvmntcal)}<br/>
            <strong>Lenti Vic.:</strong> {E(o.Ocrvlenmrc)} {E(o.Ocrvlenmod)} Col. {E(o.Ocrvlencol)} Diam. {E(o.Ocrvlendia)} Tratt. {E(o.Ocrvlentrat)} Lav. {E(o.Ocrvlenlav)}
            <div class="note"><strong>Note Vicino:</strong> {E(o.Ocvnote)}</div>
        </div>
        </body></html>
        """;
    }

    public static string GeneraHtmlLenti(ClienteDto c, LenteContattoDto s)
    {
        var dataSk = s.Lndatask.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        var dtDx = s.Lac.Lacoddt?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "";
        var dtSx = s.Lac.Lacosdt?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "";

        return $"""
        <html><head><title>Scheda L.A.C. #{s.Lnnsk} - {E(c.Cognome)} {E(c.Nome)}</title>
        {CssScheda}
        </head><body>
        <div class="header">
            <div><div class="title">SCHEDA CONTATTOLOGICA / LENTI A CONTATTO (L.A.C.)</div><div>Centro Ottico — OtticaNET 11 (Ameglia / SP)</div></div>
            <div style="text-align:right"><strong>Scheda #{s.Lnnsk}</strong><br/>Data: {dataSk}</div>
        </div>
        <div class="box">
            <strong>Cliente (ID #{c.Codcli}):</strong> {E(c.Cognome)} {E(c.Nome)} &nbsp;|&nbsp; <strong>Tel/Cell:</strong> {E(c.Cel ?? c.Tel)}
        </div>

        <strong>CHERATOMETRIA &amp; REFRAZIONE BASE</strong>
        <table>
            <tr><th>Occhio</th><th>Refr. Sf</th><th>Refr. Cil</th><th>Refr. Ax</th><th>Kerat. d1</th><th>Kerat. Ax</th><th>Kerat. d2</th><th>Schirmer</th></tr>
            <tr><td><strong>Destro (Dx)</strong></td><td>{E(s.Refrazione.Lnrlodsph)}</td><td>{E(s.Refrazione.Lnrlodcyl)}</td><td>{E(s.Refrazione.Lnrlodax)}</td><td>{E(s.Cheratometria.Lnkrodd1)}</td><td>{E(s.Cheratometria.Lnkrodax)}</td><td>{E(s.Cheratometria.Lnkrodd2)}</td><td>{E(s.Cheratometria.Lnkrodsh)}</td></tr>
            <tr><td><strong>Sinistro (Sx)</strong></td><td>{E(s.Refrazione.Lnrlossph)}</td><td>{E(s.Refrazione.Lnrloscyl)}</td><td>{E(s.Refrazione.Lnrlosax)}</td><td>{E(s.Cheratometria.Lnkrosd1)}</td><td>{E(s.Cheratometria.Lnkrosax)}</td><td>{E(s.Cheratometria.Lnkrosd2)}</td><td>{E(s.Cheratometria.Lnkrossh)}</td></tr>
        </table>

        <strong>PARAMETRI LENTI A CONTATTO APPLICATE</strong>
        <table>
            <tr><th>Occhio</th><th>Data</th><th>Marca</th><th>Tipo/Mod.</th><th>Rb</th><th>Sf</th><th>Cil</th><th>Ax</th><th>Diam.</th><th>Visus</th></tr>
            <tr><td><strong>Destro (Dx)</strong></td><td>{dtDx}</td><td>{E(s.Lac.Lacodmrc)}</td><td>{E(s.Lac.Lacodtp)}</td><td>{E(s.Lac.Lacodrb)}</td><td>{E(s.Lac.Lacodsph)}</td><td>{E(s.Lac.Lacodcyl)}</td><td>{E(s.Lac.Lacodax)}</td><td>{E(s.Lac.Lacoddia)}</td><td>{E(s.Lac.Lacodvs)}</td></tr>
            <tr><td><strong>Sinistro (Sx)</strong></td><td>{dtSx}</td><td>{E(s.Lac.Lacosmrc)}</td><td>{E(s.Lac.Lacostp)}</td><td>{E(s.Lac.Lacosrb)}</td><td>{E(s.Lac.Lacossph)}</td><td>{E(s.Lac.Lacoscyl)}</td><td>{E(s.Lac.Lacosax)}</td><td>{E(s.Lac.Lacosdia)}</td><td>{E(s.Lac.Lacosvs)}</td></tr>
        </table>
        <div class="box">
            <strong>Note Dx:</strong> {E(s.Lac.Lacdxnote)}<br/>
            <strong>Note Sx:</strong> {E(s.Lac.Lacsxnote)}
        </div>
        </body></html>
        """;
    }
}
