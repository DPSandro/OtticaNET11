using Dapper;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace OtticaNET11.Api.Features.Contabilita;

public sealed partial class TesseraSanitariaSchedulerService(
    NpgsqlDataSource ds,
    IHttpClientFactory httpFactory,
    ILogger<TesseraSanitariaSchedulerService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await EseguiControlloSchedulazioneAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                LogErroreScheduler(ex.Message);
            }
        }
    }

    private async Task EseguiControlloSchedulazioneAsync(CancellationToken ct)
    {
        await using var conn = await ds.OpenConnectionAsync(ct);
        var cfg = await conn.QuerySingleOrDefaultAsync<(string Freq, string Ora, DateOnly? Ultimo)>(
            "SELECT sts_frequenza_invio, sts_ora_invio, sts_ultimo_invio_auto FROM impostazioni_centro WHERE id = 1;");

        if (string.IsNullOrWhiteSpace(cfg.Freq) || cfg.Freq == "MANUALE")
            return;

        var oggi = DateOnly.FromDateTime(DateTime.Today);
        if (cfg.Ultimo == oggi)
            return;

        if (!TimeOnly.TryParse(cfg.Ora, out var oraTarget) || TimeOnly.FromDateTime(DateTime.Now) < oraTarget)
            return;

        var devePartire = cfg.Freq switch
        {
            "GIORNALIERO" => true,
            "SETTIMANALE" => DateTime.Today.DayOfWeek == DayOfWeek.Friday,
            "MENSILE" => DateTime.Today.Day == DateTime.DaysInMonth(DateTime.Today.Year, DateTime.Today.Month),
            _ => false
        };

        if (!devePartire)
            return;

        var idsDaInviare = (await conn.QueryAsync<int>(
            """
            SELECT d.id
            FROM documenti_fiscali d
            JOIN clienti c ON c.codcli = d.codcli
            WHERE d.tipo_documento IN ('FATTURA_SAN_TS', 'NOTA_CREDITO')
              AND d.stato_ts = 'DA_INVIARE'
              AND d.opposizione_ts = FALSE
              AND c.codfis IS NOT NULL AND LENGTH(TRIM(c.codfis)) = 16;
            """)).ToList();

        if (idsDaInviare.Count == 0)
            return;

        using var http = httpFactory.CreateClient("MEF_STS");
        var esito = await TesseraSanitariaWorkflowService.TrasmettiLottoAsync(ds, http, idsDaInviare, ct);
        if (esito?.Successo == true)
        {
            await conn.ExecuteAsync("UPDATE impostazioni_centro SET sts_ultimo_invio_auto = @Oggi WHERE id = 1;", new { Oggi = oggi });
            LogInvioAutomaticoCompletato(idsDaInviare.Count, esito.Protocollo ?? "");
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Invio automatico STS 730 completato: {Count} documenti inviati (Protocollo: {Protocollo}).")]
    private partial void LogInvioAutomaticoCompletato(int count, string protocollo);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Errore durante il ciclo dello schedulatore STS 730: {Errore}")]
    private partial void LogErroreScheduler(string errore);
}
