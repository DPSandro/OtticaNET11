using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dapper;
using Npgsql;
using OtticaNET11.Shared.Features.Clienti;
using OtticaNET11.Shared.Features.Occhiali;
using OtticaNET11.Shared.Features.Privacy;

namespace OtticaNET11.Api.Features.Privacy;

public static class PrivacyService
{
    private static readonly JsonSerializerOptions s_jsonOptions = new() { WriteIndented = true };

    public static async Task<StatoPrivacyClienteDto?> GetStatoAsync(NpgsqlDataSource ds, int codcli, CancellationToken ct)
    {
        await using var conn = await ds.OpenConnectionAsync(ct);
        var dataNasc = await conn.QuerySingleOrDefaultAsync<DateOnly?>("SELECT datanasc FROM clienti WHERE codcli = @Codcli;", new { Codcli = codcli });
        if (!await conn.ExecuteScalarAsync<bool>("SELECT EXISTS(SELECT 1 FROM clienti WHERE codcli = @Codcli);", new { Codcli = codcli }))
            return null;

        var isMinorenne = dataNasc.HasValue && dataNasc.Value > DateOnly.FromDateTime(DateTime.Today.AddYears(-18));
        var ultimaAtt = await GetUltimaAttivitaClinicaAsync(conn, codcli);
        var scadenzaMdr = ultimaAtt?.AddYears(10);
        var bloccoMdr = scadenzaMdr.HasValue && scadenzaMdr.Value > DateTime.Now;

        var consensi = (await conn.QueryAsync<ConsensoPrivacyDto>(
            "SELECT * FROM privacy_consensi WHERE codcli = @Codcli ORDER BY data_consenso DESC, id DESC;", new { Codcli = codcli })).ToList();
        var audit = (await conn.QueryAsync<AuditPrivacyDto>(
            "SELECT * FROM privacy_audit_log WHERE codcli = @Codcli ORDER BY data_ora DESC, id DESC LIMIT 50;", new { Codcli = codcli })).ToList();

        var ultimo = consensi.FirstOrDefault();
        return new StatoPrivacyClienteDto
        {
            Codcli = codcli,
            IsMinorenne = isMinorenne,
            HaConsensoSanitarioValido = ultimo?.ConsensoSanitario ?? false,
            ConsensoRichiamiAttivo = ultimo?.ConsensoRichiami ?? false,
            ConsensoMarketingAttivo = ultimo?.ConsensoMarketing ?? false,
            UltimaAttivitaClinica = ultimaAtt,
            ScadenzaObbligoMdr10Anni = scadenzaMdr,
            BloccoOblioMdrAttivo = bloccoMdr,
            StoricoConsensi = consensi,
            RegistroAudit = audit
        };
    }

    public static async Task<ConsensoPrivacyDto?> RegistraConsensoAsync(NpgsqlDataSource ds, int codcli, string operatore, RegistraConsensoRequest req, CancellationToken ct)
    {
        await using var conn = await ds.OpenConnectionAsync(ct);
        var versione = string.IsNullOrWhiteSpace(req.VersioneInformativa) ? "GDPR-SAN-2026.1" : req.VersioneInformativa;
        var haFirma = !string.IsNullOrWhiteSpace(req.FirmaBase64);
        var modalita = haFirma ? "Firma Digitale Tablet (SHA-256)" : (string.IsNullOrWhiteSpace(req.ModalitaRaccolta) ? "Digitale Operatore" : req.ModalitaRaccolta);
        var adesso = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

        string? sha256 = null;
        if (haFirma)
        {
            var payload = $"{codcli}|{adesso:O}|{versione}|{req.ConsensoSanitario}|{req.ConsensoRichiami}|{req.ConsensoMarketing}|{req.GenitoreCodfis}|{req.FirmaBase64}";
            sha256 = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
        }

        var inserted = await conn.QuerySingleOrDefaultAsync<ConsensoPrivacyDto>(
            """
            INSERT INTO privacy_consensi (codcli, versione_informativa, data_consenso, consenso_sanitario, consenso_richiami, consenso_marketing, genitore_nome_cognome, genitore_codfis, modalita_raccolta, operatore_username, note, firma_base64, impronta_sha256)
            VALUES (@Codcli, @Versione, @DataConsenso, @ConsensoSanitario, @ConsensoRichiami, @ConsensoMarketing, @GenitoreNomeCognome, @GenitoreCodfis, @Modalita, @Operatore, @Note, @FirmaBase64, @Sha256)
            RETURNING *;
            """,
            new { Codcli = codcli, Versione = versione, DataConsenso = adesso, req.ConsensoSanitario, req.ConsensoRichiami, req.ConsensoMarketing, req.GenitoreNomeCognome, GenitoreCodfis = req.GenitoreCodfis?.Trim().ToUpperInvariant(), Modalita = modalita, Operatore = operatore, req.Note, req.FirmaBase64, Sha256 = sha256 });

        if (inserted is null) return null;

        await conn.ExecuteAsync("UPDATE clienti SET flag_privacy = @Flag, aggiornato_il = NOW() WHERE codcli = @Codcli;", new { Flag = req.ConsensoSanitario, Codcli = codcli });
        var azione = req.ConsensoSanitario ? (haFirma ? "FIRMA_DIGITALE_CONSENSO" : "REGISTRAZIONE_CONSENSO") : "REVOCA_CONSENSO";
        var infoHash = sha256 is not null ? $" | SHA256: {sha256[..16]}..." : "";
        await LogAuditAsync(conn, operatore, codcli, azione, $"Ver: {versione} | San: {req.ConsensoSanitario}, Richiami: {req.ConsensoRichiami}, Mkt: {req.ConsensoMarketing} ({modalita}){infoHash}");
        return inserted;
    }

    public static async Task RegistraAuditStampaAsync(NpgsqlDataSource ds, int codcli, string operatore, CancellationToken ct)
    {
        await using var conn = await ds.OpenConnectionAsync(ct);
        await LogAuditAsync(conn, operatore, codcli, "APERTURA_INFORMATIVA", "Visualizzata informativa sanitaria Art. 13/9 GDPR.");
    }

    public static async Task<string?> EsportaFascicoloJsonAsync(NpgsqlDataSource ds, int codcli, string operatore, CancellationToken ct)
    {
        await using var conn = await ds.OpenConnectionAsync(ct);
        var cliente = await conn.QuerySingleOrDefaultAsync<ClienteDto>("SELECT * FROM clienti WHERE codcli = @Codcli;", new { Codcli = codcli });
        if (cliente is null) return null;

        var occhiali = await conn.QueryAsync<OcchialeDto>("SELECT * FROM occhiali WHERE codcli = @Codcli ORDER BY ocnsk DESC;", new { Codcli = codcli });
        var consensi = await conn.QueryAsync<ConsensoPrivacyDto>("SELECT * FROM privacy_consensi WHERE codcli = @Codcli ORDER BY data_consenso DESC;", new { Codcli = codcli });
        await LogAuditAsync(conn, operatore, codcli, "EXPORT_FASCICOLO_ART20", "Esportazione fascicolo anagrafico e prescrizioni (Portabilità Art. 20 GDPR).");

        return JsonSerializer.Serialize(new { DataEsportazione = DateTime.Now, Anagrafica = cliente, SchedeOcchiali = occhiali, StoricoConsensi = consensi }, s_jsonOptions);
    }

    public static async Task<EsitoOblioDto> EseguiOblioAsync(NpgsqlDataSource ds, int codcli, string operatore, RichiestaOblioRequest req, CancellationToken ct)
    {
        await using var conn = await ds.OpenConnectionAsync(ct);
        var scadenzaMdr = (await GetUltimaAttivitaClinicaAsync(conn, codcli))?.AddYears(10);

        if (scadenzaMdr.HasValue && scadenzaMdr.Value > DateTime.Now)
        {
            var msgBlocco = $"Cancellazione negata (Art. 17.3 GDPR e Reg. UE 2017/745 MDR): conservazione obbligatoria 10 anni fino al {scadenzaMdr.Value:dd/MM/yyyy}.";
            await LogAuditAsync(conn, operatore, codcli, "OBLIO_BLOCCATO_MDR_10ANNI", $"{msgBlocco} | Motivo: {req.MotivoRichiesta}");
            return new EsitoOblioDto(false, msgBlocco, scadenzaMdr);
        }

        await conn.ExecuteAsync("UPDATE clienti SET nome = 'ANONIMIZZATO', cognome = @Anon, datanasc = NULL, codfis = NULL, indirizzo = NULL, citta = NULL, prov = NULL, cap = NULL, tel = NULL, cel = NULL, flag_privacy = FALSE, aggiornato_il = NOW() WHERE codcli = @Codcli;", new { Anon = $"OBLIO-{codcli}", Codcli = codcli });
        var msgOk = $"Dati identificativi cliente #{codcli} pseudonimizzati irreversibilmente (Art. 17 GDPR).";
        await LogAuditAsync(conn, operatore, codcli, "PSEUDONIMIZZAZIONE_ART17", $"{msgOk} | Motivo: {req.MotivoRichiesta}");
        return new EsitoOblioDto(true, msgOk, null);
    }

    private static Task<DateTime?> GetUltimaAttivitaClinicaAsync(NpgsqlConnection conn, int codcli) =>
        conn.ExecuteScalarAsync<DateTime?>("SELECT GREATEST((SELECT MAX(ocdatask) FROM occhiali WHERE codcli = @Codcli), (SELECT MAX(lndatask) FROM lenti WHERE codcli = @Codcli));", new { Codcli = codcli });

    private static Task<int> LogAuditAsync(NpgsqlConnection conn, string operatore, int codcli, string azione, string dettagli) =>
        conn.ExecuteAsync("INSERT INTO privacy_audit_log (data_ora, operatore_username, codcli, azione, dettagli) VALUES (NOW(), @Operatore, @Codcli, @Azione, @Dettagli);", new { Operatore = operatore, Codcli = codcli, Azione = azione, Dettagli = dettagli });

}
