using Dapper;
using Npgsql;
using OtticaNET11.Shared.Features.Clienti;
using OtticaNET11.Shared.Features.Contabilita;

namespace OtticaNET11.Api.Features.Contabilita;

public static class TesseraSanitariaWorkflowService
{
    public static async Task<EsitoInvioTsDto?> TrasmettiTelematicoAsync(NpgsqlDataSource ds, HttpClient http, int id, CancellationToken ct)
    {
        await using var conn = await ds.OpenConnectionAsync(ct);
        var doc = await conn.QuerySingleOrDefaultAsync<DocumentoFiscaleDto>("SELECT * FROM documenti_fiscali WHERE id = @Id;", new { Id = id });
        if (doc is null) return null;

        var righe = (await conn.QueryAsync<RigaDocumentoDto>("SELECT * FROM documenti_fiscali_righe WHERE documento_id = @Id ORDER BY numero_linea;", new { Id = id })).ToList();
        doc.Righe.AddRange(righe);

        var cliente = await conn.QuerySingleAsync<ClienteDto>("SELECT * FROM clienti WHERE codcli = @Codcli;", new { doc.Codcli });
        var centro = await ContabilitaService.GetImpostazioniAsync(ds, ct);
        var xml730 = TesseraSanitariaService.GeneraXml730(centro, cliente, doc);
        var nomeFile = $"TS730_{doc.Anno}_{doc.Numero:00000}.xml";

        try
        {
            var (ok, cod, desc, prot) = await TesseraSanitariaSoapClient.InviaZipSoapAsync(http, centro, nomeFile, xml730, ct);
            var nuovoStato = ok ? "INVIATO_MEF" : "ERRORE_INVIO";
            await conn.ExecuteAsync(
                "UPDATE documenti_fiscali SET stato_ts = @Stato, protocollo_ts = COALESCE(@Prot, protocollo_ts), esito_descrizione_ts = @Desc WHERE id = @Id;",
                new { Stato = nuovoStato, Prot = prot, Desc = $"{cod}: {desc}", Id = id });

            return new EsitoInvioTsDto(ok, $"[{centro.StsAmbiente}] {cod}: {desc}", prot, xml730);
        }
        catch (Exception ex)
        {
            await conn.ExecuteAsync(
                "UPDATE documenti_fiscali SET stato_ts = 'ERRORE_RETE', esito_descrizione_ts = @Err WHERE id = @Id;",
                new { Err = ex.Message, Id = id });

            return new EsitoInvioTsDto(false, $"Errore comunicazione MEF ({centro.StsAmbiente}): {ex.Message}", null, xml730);
        }
    }

    public static async Task<EsitoInvioTsDto?> VerificaEsitoERicevutaAsync(NpgsqlDataSource ds, HttpClient http, int id, CancellationToken ct)
    {
        await using var conn = await ds.OpenConnectionAsync(ct);
        var doc = await conn.QuerySingleOrDefaultAsync<DocumentoFiscaleDto>("SELECT * FROM documenti_fiscali WHERE id = @Id;", new { Id = id });
        if (doc is null || string.IsNullOrWhiteSpace(doc.ProtocolloTs)) return null;

        var centro = await ContabilitaService.GetImpostazioniAsync(ds, ct);
        try
        {
            var (accettato, stato, desc, pdfBase64) = await TesseraSanitariaSoapClient.RichiediEsitoAsync(http, centro, doc.ProtocolloTs, ct);
            await conn.ExecuteAsync(
                "UPDATE documenti_fiscali SET stato_ts = @Stato, esito_descrizione_ts = @Desc, ricevuta_ts_pdf_base64 = COALESCE(@Pdf, ricevuta_ts_pdf_base64) WHERE id = @Id;",
                new { Stato = stato, Desc = desc, Pdf = pdfBase64, Id = id });

            return new EsitoInvioTsDto(accettato, desc, doc.ProtocolloTs, "");
        }
        catch (Exception ex)
        {
            return new EsitoInvioTsDto(false, $"Errore verifica esito MEF: {ex.Message}", doc.ProtocolloTs, "");
        }
    }

    public static async Task<byte[]?> GetRicevutaPdfAsync(NpgsqlDataSource ds, int id, CancellationToken ct)
    {
        await using var conn = await ds.OpenConnectionAsync(ct);
        var base64 = await conn.QuerySingleOrDefaultAsync<string?>("SELECT ricevuta_ts_pdf_base64 FROM documenti_fiscali WHERE id = @Id;", new { Id = id });
        return string.IsNullOrWhiteSpace(base64) ? null : Convert.FromBase64String(base64);
    }
}
