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

        const string createTablesSql = """
            CREATE TABLE IF NOT EXISTS utenti (
                id UUID PRIMARY KEY,
                username VARCHAR(50) NOT NULL UNIQUE,
                password_hash TEXT NOT NULL,
                nome_completo VARCHAR(120) NOT NULL,
                ruolo VARCHAR(30) NOT NULL,
                attivo BOOLEAN NOT NULL DEFAULT TRUE,
                creato_il TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );

            CREATE TABLE IF NOT EXISTS refresh_tokens (
                id UUID PRIMARY KEY,
                utente_id UUID NOT NULL REFERENCES utenti(id) ON DELETE CASCADE,
                token_hash VARCHAR(128) NOT NULL UNIQUE,
                scade_il TIMESTAMPTZ NOT NULL,
                revocato_il TIMESTAMPTZ NULL,
                creato_il TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );

            CREATE INDEX IF NOT EXISTS idx_refresh_tokens_utente ON refresh_tokens(utente_id);
            """;

        await conn.ExecuteAsync(createTablesSql);

        // Crea il primo utente Titolare se la tabella utenti è vuota
        var utentiCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM utenti;");
        if (utentiCount == 0)
        {
            var hasher = new PasswordHasher<string>();
            var usernameDefault = "admin";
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

            logger.LogWarning("Creato utente iniziale '{Username}' con ruolo '{Ruolo}'. Cambiare la password al primo accesso!", usernameDefault, Ruoli.Titolare);
        }
    }
}
