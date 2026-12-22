using System.Reflection;
using Dapper;
using Microsoft.AspNetCore.Identity;
using Npgsql;
using OtticaNET11.Shared.Security;

namespace OtticaNET11.Api.Data;

public sealed class DbInitializer(NpgsqlDataSource dataSource, ILogger<DbInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);

        await conn.ExecuteAsync("""
            CREATE TABLE IF NOT EXISTS schema_migrations (
                versione VARCHAR(255) PRIMARY KEY,
                applicata_il TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );
            """);

        var assembly = Assembly.GetExecutingAssembly();
        var migrationResources = assembly.GetManifestResourceNames()
            .Where(name => name.Contains(".Data.Migrations.") && name.EndsWith(".pgsql", StringComparison.OrdinalIgnoreCase))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        foreach (var resourceName in migrationResources)
        {
            var giaApplicata = await conn.ExecuteScalarAsync<bool>(
                "SELECT EXISTS(SELECT 1 FROM schema_migrations WHERE versione = @Versione);",
                new { Versione = resourceName });

            if (giaApplicata)
                continue;

            await using var stream = assembly.GetManifestResourceStream(resourceName)!;
            using var reader = new StreamReader(stream);
            var sql = await reader.ReadToEndAsync(ct);

            await using var tx = await conn.BeginTransactionAsync(ct);
            await conn.ExecuteAsync(sql, transaction: tx);
            await conn.ExecuteAsync(
                "INSERT INTO schema_migrations (versione) VALUES (@Versione);",
                new { Versione = resourceName },
                transaction: tx);
            await tx.CommitAsync(ct);

            logger.LogInformation("Applicata migrazione database: {Migration}", resourceName);
        }

        // Seed primo utente Titolare se la tabella utenti è vuota
        var utentiCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM utenti;");
        if (utentiCount == 0)
        {
            var hasher = new PasswordHasher<string>();
            const string usernameDefault = "admin";
            var passwordHash = hasher.HashPassword(usernameDefault, "Admin123!");

            await conn.ExecuteAsync(
                """
                INSERT INTO utenti (id, username, password_hash, nome_completo, ruolo, attivo)
                VALUES (@Id, @Username, @PasswordHash, @NomeCompleto, @Ruolo, TRUE);
                """,
                new
                {
                    Id = Guid.CreateVersion7(),
                    Username = usernameDefault,
                    PasswordHash = passwordHash,
                    NomeCompleto = "Titolare Ottica",
                    Ruolo = Ruoli.Titolare
                });

            logger.LogWarning("Creato utente iniziale '{Username}' con ruolo '{Ruolo}'.", usernameDefault, Ruoli.Titolare);
        }
    }
}
