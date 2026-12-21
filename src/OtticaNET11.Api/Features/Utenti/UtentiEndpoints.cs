using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Identity;
using Npgsql;
using OtticaNET11.Api.Common.Security;
using OtticaNET11.Shared.Features.Utenti;
using OtticaNET11.Shared.Security;

namespace OtticaNET11.Api.Features.Utenti;

public static class UtentiEndpoints
{
    private static readonly HashSet<string> RuoliValidi =
        [Ruoli.Titolare, Ruoli.Ottico, Ruoli.Commesso];

    public static IEndpointRouteBuilder MapUtentiEndpoints(this IEndpointRouteBuilder app)
    {
        // Gruppo protetto: accessibile solo al Titolare
        var adminGroup = app.MapGroup("/api/utenti")
            .WithTags("Gestione Operatori")
            .RequireAuthorization(PolicyNames.SoloTitolare);

        // 1. ELENCO OPERATORI
        adminGroup.MapGet("/", async (NpgsqlDataSource dataSource, CancellationToken ct) =>
        {
            await using var conn = await dataSource.OpenConnectionAsync(ct);

            var utenti = await conn.QueryAsync<UtenteDto>(
                """
                SELECT id, username, nome_completo, ruolo, attivo, creato_il
                FROM utenti
                ORDER BY attivo DESC, nome_completo ASC;
                """);

            return Results.Ok(utenti);
        });

        // 2. CREA NUOVO OPERATORE (Ottico, Commesso o altro Titolare)
        adminGroup.MapPost("/", async (
            CreaUtenteRequest request,
            NpgsqlDataSource dataSource,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Username) ||
                string.IsNullOrWhiteSpace(request.Password) ||
                string.IsNullOrWhiteSpace(request.NomeCompleto))
            {
                return Results.BadRequest(new { Message = "Username, password e nome completo sono obbligatori." });
            }

            if (request.Password.Length < 8)
                return Results.BadRequest(new { Message = "La password deve contenere almeno 8 caratteri." });

            if (!RuoliValidi.Contains(request.Ruolo))
                return Results.BadRequest(new { Message = $"Ruolo non valido. Valori ammessi: {string.Join(", ", RuoliValidi)}." });

            await using var conn = await dataSource.OpenConnectionAsync(ct);

            var esiste = await conn.ExecuteScalarAsync<bool>(
                "SELECT EXISTS(SELECT 1 FROM utenti WHERE LOWER(username) = LOWER(@Username));",
                new { Username = request.Username.Trim() });

            if (esiste)
                return Results.Conflict(new { Message = $"Lo username '{request.Username}' è già in uso." });

            var hasher = new PasswordHasher<string>();
            var usernamePulito = request.Username.Trim();
            var passwordHash = hasher.HashPassword(usernamePulito, request.Password);
            var nuovoId = Guid.CreateVersion7();

            var creato = await conn.QuerySingleAsync<UtenteDto>(
                """
                INSERT INTO utenti (id, username, password_hash, nome_completo, ruolo, attivo)
                VALUES (@Id, @Username, @PasswordHash, @NomeCompleto, @Ruolo, TRUE)
                RETURNING id, username, nome_completo, ruolo, attivo, creato_il;
                """,
                new
                {
                    Id = nuovoId,
                    Username = usernamePulito,
                    PasswordHash = passwordHash,
                    NomeCompleto = request.NomeCompleto.Trim(),
                    request.Ruolo
                });

            return Results.Created($"/api/utenti/{creato.Id}", creato);
        });

        // 3. AGGIORNA DATI / RUOLO / STATO ATTIVO OPERATORE
        adminGroup.MapPut("/{id:guid}", async (
            Guid id,
            AggiornaUtenteRequest request,
            ClaimsPrincipal currentUser,
            NpgsqlDataSource dataSource,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.NomeCompleto))
                return Results.BadRequest(new { Message = "Il nome completo è obbligatorio." });

            if (!RuoliValidi.Contains(request.Ruolo))
                return Results.BadRequest(new { Message = "Ruolo non valido." });

            var currentUserId = currentUser.FindFirstValue(ClaimTypes.NameIdentifier);
            if (currentUserId == id.ToString() && (!request.Attivo || request.Ruolo != Ruoli.Titolare))
                return Results.BadRequest(new { Message = "Non puoi disattivare o togliere il ruolo Titolare al tuo stesso account." });

            await using var conn = await dataSource.OpenConnectionAsync(ct);

            var aggiornato = await conn.QuerySingleOrDefaultAsync<UtenteDto>(
                """
                UPDATE utenti
                SET nome_completo = @NomeCompleto,
                    ruolo = @Ruolo,
                    attivo = @Attivo
                WHERE id = @Id
                RETURNING id, username, nome_completo, ruolo, attivo, creato_il;
                """,
                new
                {
                    Id = id,
                    NomeCompleto = request.NomeCompleto.Trim(),
                    request.Ruolo,
                    request.Attivo
                });

            if (aggiornato is null)
                return Results.NotFound(new { Message = "Operatore non trovato." });

            // Se l'operatore è stato disattivato, revoca subito i suoi refresh token
            if (!request.Attivo)
            {
                await conn.ExecuteAsync(
                    "UPDATE refresh_tokens SET revocato_il = NOW() WHERE utente_id = @Id AND revocato_il IS NULL;",
                    new { Id = id });
            }

            return Results.Ok(aggiornato);
        });

        // 4. RESET PASSWORD OPERATORE (da parte del Titolare)
        adminGroup.MapPatch("/{id:guid}/password", async (
            Guid id,
            ResetPasswordRequest request,
            NpgsqlDataSource dataSource,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.NuovaPassword) || request.NuovaPassword.Length < 8)
                return Results.BadRequest(new { Message = "La nuova password deve contenere almeno 8 caratteri." });

            await using var conn = await dataSource.OpenConnectionAsync(ct);

            var username = await conn.QuerySingleOrDefaultAsync<string>(
                "SELECT username FROM utenti WHERE id = @Id;",
                new { Id = id });

            if (username is null)
                return Results.NotFound(new { Message = "Operatore non trovato." });

            var hasher = new PasswordHasher<string>();
            var newHash = hasher.HashPassword(username, request.NuovaPassword);

            await conn.ExecuteAsync(
                """
                UPDATE utenti SET password_hash = @PasswordHash WHERE id = @Id;
                UPDATE refresh_tokens SET revocato_il = NOW() WHERE utente_id = @Id AND revocato_il IS NULL;
                """,
                new { Id = id, PasswordHash = newHash });

            return Results.NoContent();
        });

        // 5. CAMBIO PROPRIA PASSWORD (per qualsiasi operatore autenticato, incluso il primo cambio di admin)
        app.MapPost("/api/utenti/cambia-mia-password", async (
            CambiaMiaPasswordRequest request,
            ClaimsPrincipal currentUser,
            NpgsqlDataSource dataSource,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.NuovaPassword) || request.NuovaPassword.Length < 8)
                return Results.BadRequest(new { Message = "La nuova password deve contenere almeno 8 caratteri." });

            if (!Guid.TryParse(currentUser.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return Results.Unauthorized();

            await using var conn = await dataSource.OpenConnectionAsync(ct);

            var utente = await conn.QuerySingleOrDefaultAsync<UtenteDb>(
                "SELECT id, username, password_hash, nome_completo, ruolo, attivo FROM utenti WHERE id = @Id;",
                new { Id = userId });

            if (utente is null || !utente.Attivo)
                return Results.Unauthorized();

            var hasher = new PasswordHasher<string>();
            if (hasher.VerifyHashedPassword(utente.Username, utente.PasswordHash, request.VecchiaPassword) == PasswordVerificationResult.Failed)
                return Results.BadRequest(new { Message = "La password attuale non è corretta." });

            var newHash = hasher.HashPassword(utente.Username, request.NuovaPassword);

            await conn.ExecuteAsync(
                """
                UPDATE utenti SET password_hash = @PasswordHash WHERE id = @Id;
                UPDATE refresh_tokens SET revocato_il = NOW() WHERE utente_id = @Id AND revocato_il IS NULL;
                """,
                new { Id = userId, PasswordHash = newHash });

            return Results.NoContent();
        })
        .WithTags("Gestione Operatori")
        .RequireAuthorization();

        return app;
    }
}
