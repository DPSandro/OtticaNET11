using Dapper;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using OtticaNET11.Api.Common.Endpoints;
using OtticaNET11.Shared.Security;

namespace OtticaNET11.Api.Features.Admin;

public sealed class ImportaDumpEndpoints : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/admin/importa-dump", async (
            IFormFile file,
            NpgsqlDataSource dataSource,
            CancellationToken ct,
            bool svuotaPrima = false) =>
        {
            if (file is null || file.Length == 0)
                return Results.BadRequest(new { Message = "Seleziona un file dump .sql valido." });

            var clientiSql = new List<string>();
            var occhialiSql = new List<string>();
            var lentiSql = new List<string>();

            using var reader = new StreamReader(file.OpenReadStream());
            while (await reader.ReadLineAsync(ct) is { } line)
            {
                var trimmed = line.Trim();
                if (!trimmed.StartsWith("INSERT INTO ", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (trimmed.StartsWith("INSERT INTO \"clienti\"", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.StartsWith("INSERT INTO clienti", StringComparison.OrdinalIgnoreCase))
                {
                    clientiSql.Add(NormalizzaInsert(trimmed));
                }
                else if (trimmed.StartsWith("INSERT INTO \"Occhiali\"", StringComparison.OrdinalIgnoreCase) ||
                         trimmed.StartsWith("INSERT INTO occhiali", StringComparison.OrdinalIgnoreCase))
                {
                    occhialiSql.Add(NormalizzaInsert(trimmed));
                }
                else if (trimmed.StartsWith("INSERT INTO \"lenti\"", StringComparison.OrdinalIgnoreCase) ||
                         trimmed.StartsWith("INSERT INTO lenti", StringComparison.OrdinalIgnoreCase))
                {
                    lentiSql.Add(NormalizzaInsert(trimmed));
                }
            }

            await using var conn = await dataSource.OpenConnectionAsync(ct);

            if (svuotaPrima)
            {
                await conn.ExecuteAsync("TRUNCATE TABLE lenti, occhiali, clienti RESTART IDENTITY CASCADE;");
            }

            var clientiImportati = 0;
            var occhialiImportati = 0;
            var lentiImportate = 0;
            var orfaniSaltati = 0;

            foreach (var sql in clientiSql)
                clientiImportati += await conn.ExecuteAsync(sql);

            foreach (var sql in occhialiSql)
            {
                try
                {
                    occhialiImportati += await conn.ExecuteAsync(sql);
                }
                catch (PostgresException ex) when (ex.SqlState == "23503")
                {
                    orfaniSaltati++;
                }
            }

            foreach (var sql in lentiSql)
            {
                try
                {
                    lentiImportate += await conn.ExecuteAsync(sql);
                }
                catch (PostgresException ex) when (ex.SqlState == "23503")
                {
                    orfaniSaltati++;
                }
            }

            // Riallinea le sequence IDENTITY (partendo da -1 così anche codcli = 0 viene gestito correttamente)
            await conn.ExecuteAsync("""
                SELECT setval(pg_get_serial_sequence('clienti', 'codcli'), COALESCE((SELECT MAX(codcli) FROM clienti), -1) + 1, false);
                SELECT setval(pg_get_serial_sequence('occhiali', 'id'), COALESCE((SELECT MAX(id) FROM occhiali), 0) + 1, false);
                SELECT setval(pg_get_serial_sequence('lenti', 'id'), COALESCE((SELECT MAX(id) FROM lenti), 0) + 1, false);
                """);

            return Results.Ok(new
            {
                Messaggio = "Importazione completata con successo.",
                ClientiElaborati = clientiSql.Count,
                ClientiNuoviInseriti = clientiImportati,
                OcchialiElaborati = occhialiSql.Count,
                OcchialiNuoviInseriti = occhialiImportati,
                LentiElaborate = lentiSql.Count,
                LentiNuoveInserite = lentiImportate,
                OrfaniSaltati = orfaniSaltati
            });
        })
        .WithTags("Amministrazione")
        .RequireAuthorization(PolicyNames.SoloTitolare)
        .DisableAntiforgery()
        .WithMetadata(new RequestSizeLimitAttribute(200_000_000));
    }

    private static string NormalizzaInsert(string rawInsert)
    {
        var valuesIdx = rawInsert.IndexOf(" VALUES", StringComparison.OrdinalIgnoreCase);
        if (valuesIdx < 0)
            return rawInsert;

        var header = rawInsert[..valuesIdx]
            .Replace("\"Occhiali\"", "occhiali", StringComparison.OrdinalIgnoreCase)
            .Replace("\"FlagPrivacy\"", "flag_privacy", StringComparison.OrdinalIgnoreCase)
            .Replace("\"", "", StringComparison.Ordinal)
            .ToLowerInvariant();

        var valuesPart = rawInsert[valuesIdx..].TrimEnd(';');

        return $"{header}{valuesPart} ON CONFLICT DO NOTHING;";
    }
}
