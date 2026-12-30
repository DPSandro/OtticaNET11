using System.Text.Json;
using Dapper;
using Npgsql;

namespace OtticaNET11.Tests;

public sealed record DumpTestSeed(
    int CodcliAtteso,
    string ClienteInsertSql,
    string OcchialeInsertSql,
    string LenteInsertSql);

public static class LegacyDumpLoader
{
    private static readonly JsonSerializerOptions s_jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static DumpTestSeed LoadSeed()
    {
        var localPath = Path.Combine(AppContext.BaseDirectory, "TestData.local.json");
        if (File.Exists(localPath))
        {
            var json = File.ReadAllText(localPath);
            var localSeed = JsonSerializer.Deserialize<DumpTestSeed>(json, s_jsonOptions);
            if (localSeed is not null)
                return localSeed;
        }

        // Fallback anonimo sicuro per GitHub / CI
        return new DumpTestSeed(
            CodcliAtteso: 4034,
            ClienteInsertSql: """
                INSERT INTO "clienti" ("codcli", "dataskcli", "nome", "cognome", "datanasc", "codfis", "sesso", "indirizzo", "citta", "Prov", "cap", "tel", "Cel", "FlagPrivacy")
                VALUES (4034, '2014-04-04 00:00:00', E'Elena', E'Bianchi', '1964-12-29 00:00:00', E'', E'1', E'via ratti 1', E'ameglia', E'sp', E'19034', E'', E'', E'1');
                """,
            OcchialeInsertSql: """
                INSERT INTO "Occhiali" ("ID", "codcli", "ocnsk", "ocdatask", "ocrlodsph", "ocrlossph", "ocrlodcyl", "ocrloscyl", "ocrlodax", "ocrlosax", "ocrlodadd", "ocrlosadd", "ocrloddp", "ocrlosdp", "ocrlodvs", "ocrlosvs", "OcrlDom", "ocLnote")
                VALUES (1001, 4034, 1, '2023-05-10 00:00:00', E'-1.25', E'-1.50', E'-0.50', E'-0.25', E'90', E'85', E'+1.50', E'+1.50', E'31.5', E'31.5', E'10/10', E'10/10', E'D', E'Progressivo test');
                """,
            LenteInsertSql: """
                INSERT INTO "lenti" ("ID", "lnnsk", "codcli", "lndatask", "lacoddt", "lacosdt", "lacodmrc", "lacosmrc", "lacodtp", "lacostp", "lacodrb", "lacosrb", "lacodsph", "lacossph", "lacoddia", "lacosdia", "LACDxNote", "LACSxNote")
                VALUES (2001, 1, 4034, '2023-06-15 00:00:00', '2023-06-15 00:00:00', '2023-06-15 00:00:00', E'Alcon', E'Alcon', E'Total1', E'Total1', E'8.50', E'8.50', E'-1.25', E'-1.50', E'14.1', E'14.1', E'OK', E'Confortevole');
                """);
    }

    public static string NormalizeLegacySql(string rawSql) => rawSql
        .Replace("\"Occhiali\"", "occhiali", StringComparison.OrdinalIgnoreCase)
        .Replace("\"FlagPrivacy\"", "flag_privacy", StringComparison.OrdinalIgnoreCase)
        .Replace("\"", "", StringComparison.Ordinal)
        .ToLowerInvariant();

    public static async Task ImportSeedAsync(string connectionString, DumpTestSeed seed)
    {
        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        await conn.ExecuteAsync("""
            DELETE FROM utenti WHERE username <> 'admin';
            TRUNCATE TABLE lenti, occhiali, clienti RESTART IDENTITY CASCADE;
            """);

        await conn.ExecuteAsync(NormalizeLegacySql(seed.ClienteInsertSql));

        if (!string.IsNullOrWhiteSpace(seed.OcchialeInsertSql))
            await conn.ExecuteAsync(NormalizeLegacySql(seed.OcchialeInsertSql));

        if (!string.IsNullOrWhiteSpace(seed.LenteInsertSql))
            await conn.ExecuteAsync(NormalizeLegacySql(seed.LenteInsertSql));

        // Riallinea le sequence IDENTITY dopo gli INSERT espliciti
        await conn.ExecuteAsync("""
            SELECT setval(pg_get_serial_sequence('clienti', 'codcli'), COALESCE((SELECT MAX(codcli) FROM clienti), 0) + 1, false);
            SELECT setval(pg_get_serial_sequence('occhiali', 'id'), COALESCE((SELECT MAX(id) FROM occhiali), 0) + 1, false);
            SELECT setval(pg_get_serial_sequence('lenti', 'id'), COALESCE((SELECT MAX(id) FROM lenti), 0) + 1, false);
            """);
    }
}
