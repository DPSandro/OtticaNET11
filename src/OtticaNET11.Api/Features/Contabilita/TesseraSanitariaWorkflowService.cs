using Dapper;
using Npgsql;
using OtticaNET11.Shared.Features.Clienti;
using OtticaNET11.Shared.Features.Contabilita;

namespace OtticaNET11.Api.Features.Contabilita;

public static class TesseraSanitariaWorkflowService
{
    public static async Task<List<VoceCodaTsDto>> GetCodaTsAsync(NpgsqlDataSource ds, CancellationToken ct)
    {
        await using var conn = await ds.OpenConnectionAsync(ct);
        return (await conn.QueryAsync<VoceCodaTsDto>(
            """
            SELECT d.id, d.codcli, (c.cognome || ' ' || c.nome) AS cliente_nome_completo,
                   c.codfis AS cliente_codfis, d.numero, d.anno, d.data_emissione,
                   d.totale_documento, d.pagato_tracciabile, d.stato_ts, d.protocollo_ts,
                   d.esito_descrizione_ts,
                   (d.ricevuta_ts_pdf_base64 IS NOT NULL AND d.ricevuta_ts_pdf_base64 <> '') AS ha_ricevuta_pdf
            FROM documenti_fiscali d
            JOIN clienti c ON c.codcli = d.codcli
            WHERE d.tipo_documento IN ('FATTURA_SAN_TS', 'NOTA_CREDITO')
              AND d.stato_ts <> 'OPPOSIZIONE'
            ORDER BY (d.stato_ts = 'DA_INVIARE') DESC, d.data_emissione DESC, d.numero DESC
            LIMIT 200;
            """)).ToList();
    }

    public static Task<EsitoInvioTsDto?> TrasmettiTelematicoAsync(NpgsqlDataSource ds, HttpClient http, int id, CancellationToken ct) =>
        TrasmettiLottoAsync(ds, http, [id], ct);

    public static async Task<EsitoInvioTsDto?> TrasmettiLottoAsync(NpgsqlDataSource ds, HttpClient http, IReadOnlyList<int> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return null;

        await using var conn = await ds.OpenConnectionAsync(ct);
        var docs = (await conn.QueryAsync<DocumentoFiscaleDto>(
            "SELECT * FROM documenti_fiscali WHERE id = ANY(@Ids) ORDER BY data_emissione, numero;",
            new { Ids = ids.ToArray() })).ToList();

        if (docs.Count == 0) return null;

        var elementi = new List<(ClienteDto Cliente, DocumentoFiscaleDto Doc)>();
        foreach (var doc in docs)
        {
            var righe = (await conn.QueryAsync<RigaDocumentoDto>(
                "SELECT * FROM documenti_fiscali_righe WHERE documento_id = @Id ORDER BY numero_linea;",
                new { doc.Id })).ToList();
            doc.Righe.AddRange(righe);

            var cliente = await conn.QuerySingleAsync<ClienteDto>("SELECT * FROM clienti WHERE codcli = @Codcli;", new { doc.Codcli });
            elementi.Add((cliente, doc));
        }

        var centro = await ContabilitaService.GetImpostazioniAsync(ds, ct);
        var xml730 = TesseraSanitariaService.GeneraXmlLotto730(centro, elementi);
        var nomeFile = docs.Count == 1
            ? $"TS730_{docs[0].Anno}_{docs[0].Numero:00000}.xml"
            : $"TS730_LOTTO_{DateTime.Now:yyyyMMdd_HHmmss}_{docs.Count}doc.xml";

        var docIds = docs.Select(d => d.Id).ToArray();
        try
        {
            var (ok, cod, desc, prot) = await TesseraSanitariaSoapClient.InviaZipSoapAsync(http, centro, nomeFile, xml730, ct);
            var nuovoStato = ok ? "INVIATO_MEF" : "ERRORE_INVIO";
            await conn.ExecuteAsync(
                "UPDATE documenti_fiscali SET stato_ts = @Stato, protocollo_ts = COALESCE(@Prot, protocollo_ts), esito_descrizione_ts = @Desc WHERE id = ANY(@Ids);",
                new { Stato = nuovoStato, Prot = prot, Desc = $"{cod}: {desc}", Ids = docIds });

            return new EsitoInvioTsDto(ok, $"[{centro.StsAmbiente}] Lotto {docs.Count} doc — {cod}: {desc}", prot, xml730);
        }
        catch (Exception ex)
        {
            await conn.ExecuteAsync(
                "UPDATE documenti_fiscali SET stato_ts = 'ERRORE_RETE', esito_descrizione_ts = @Err WHERE id = ANY(@Ids);",
                new { Err = ex.Message, Ids = docIds });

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
                "UPDATE documenti_fiscali SET stato_ts = @Stato, esito_descrizione_ts = @Desc, ricevuta_ts_pdf_base64 = COALESCE(@Pdf, ricevuta_ts_pdf_base64) WHERE protocollo_ts = @Prot;",
                new { Stato = stato, Desc = desc, Pdf = pdfBase64, Prot = doc.ProtocolloTs });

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
