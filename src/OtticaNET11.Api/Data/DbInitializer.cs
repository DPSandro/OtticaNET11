using System.Reflection;
using Dapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Npgsql;
using OtticaNET11.Shared.Security;

namespace OtticaNET11.Api.Data;

public sealed partial class DbInitializer(NpgsqlDataSource dataSource, ILogger<DbInitializer> logger)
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
        var migrations = assembly.GetManifestResourceNames()
            .Where(r => r.EndsWith(".pgsql", StringComparison.OrdinalIgnoreCase))
            .OrderBy(r => r, StringComparer.Ordinal)
            .ToList();

        foreach (var resourceName in migrations)
        {
            var applied = await conn.ExecuteScalarAsync<bool>(
                "SELECT EXISTS(SELECT 1 FROM schema_migrations WHERE versione = @Versione);",
                new { Versione = resourceName });

            if (applied)
                continue;

            await using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Risorsa migrazione non trovata: {resourceName}");
            using var reader = new StreamReader(stream);
            var sql = await reader.ReadToEndAsync(ct);

            await using var tx = await conn.BeginTransactionAsync(ct);
            await conn.ExecuteAsync(sql, transaction: tx);
            await conn.ExecuteAsync(
                "INSERT INTO schema_migrations (versione) VALUES (@Versione);",
                new { Versione = resourceName },
                transaction: tx);
            await tx.CommitAsync(ct);

            LogMigrazioneApplicata(resourceName);
        }

        var hasUsers = await conn.ExecuteScalarAsync<bool>("SELECT EXISTS(SELECT 1 FROM utenti);");
        if (!hasUsers)
        {
            var hasher = new PasswordHasher<string>();
            var hash = hasher.HashPassword("admin", "Admin123!");
            await conn.ExecuteAsync("""
                INSERT INTO utenti (username, password_hash, nome_completo, ruolo, attivo)
                VALUES ('admin', @Hash, 'Amministratore Titolare', @Ruolo, TRUE);
                """,
                new { Hash = hash, Ruolo = Ruoli.Titolare });

            LogUtenteAdminCreato();
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Migrazione {MigrationName} applicata con successo.")]
    private partial void LogMigrazioneApplicata(string migrationName);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Creato utente iniziale 'admin' con password predefinita. Cambiarla al primo accesso!")]
    private partial void LogUtenteAdminCreato();
}
