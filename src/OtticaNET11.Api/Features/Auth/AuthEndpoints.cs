using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Identity;
using Npgsql;
using OtticaNET11.Api.Common.Security;
using OtticaNET11.Shared.Security;

namespace OtticaNET11.Api.Features.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Autenticazione");

        // 1. LOGIN
        group.MapPost("/login", async (
            LoginRequest request,
            NpgsqlDataSource dataSource,
            JwtTokenGenerator tokenGenerator,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                return Results.BadRequest(new { Message = "Username e password sono obbligatori." });

            await using var conn = await dataSource.OpenConnectionAsync(ct);

            var utente = await conn.QuerySingleOrDefaultAsync<UtenteDb>(
                """
                SELECT id, username, password_hash, nome_completo, ruolo, attivo
                FROM utenti
                WHERE LOWER(username) = LOWER(@Username);
                """,
                new { request.Username });

            if (utente is null || !utente.Attivo)
                return Results.Unauthorized();

            var hasher = new PasswordHasher<string>();
            var verifyResult = hasher.VerifyHashedPassword(utente.Username, utente.PasswordHash, request.Password);
            if (verifyResult == PasswordVerificationResult.Failed)
                return Results.Unauthorized();

            var (accessToken, expiresAt) = tokenGenerator.GenerateAccessToken(utente);
            var (rawRefresh, hashRefresh) = JwtTokenGenerator.GenerateRefreshToken();

            await conn.ExecuteAsync(
                """
                INSERT INTO refresh_tokens (id, utente_id, token_hash, scade_il)
                VALUES (@Id, @UtenteId, @TokenHash, @ScadeIl);
                """,
                new
                {
                    Id = Guid.CreateVersion7(),
                    UtenteId = utente.Id,
                    TokenHash = hashRefresh,
                    ScadeIl = DateTimeOffset.UtcNow.AddDays(14)
                });

            return Results.Ok(new AuthResponse(
                accessToken,
                rawRefresh,
                expiresAt,
                utente.Username,
                utente.NomeCompleto,
                utente.Ruolo));
        });

        // 2. REFRESH TOKEN (con rotazione automatica)
        group.MapPost("/refresh", async (
            RefreshTokenRequest request,
            NpgsqlDataSource dataSource,
            JwtTokenGenerator tokenGenerator,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
                return Results.BadRequest(new { Message = "Refresh token mancante." });

            var incomingHash = JwtTokenGenerator.HashRefreshToken(request.RefreshToken);

            await using var conn = await dataSource.OpenConnectionAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);

            var storedToken = await conn.QuerySingleOrDefaultAsync<(Guid Id, Guid UtenteId, DateTimeOffset ScadeIl, DateTimeOffset? RevocatoIl)>(
                """
                SELECT id, utente_id, scade_il, revocato_il
                FROM refresh_tokens
                WHERE token_hash = @TokenHash
                FOR UPDATE;
                """,
                new { TokenHash = incomingHash },
                tx);

            if (storedToken == default || storedToken.RevocatoIl is not null || storedToken.ScadeIl <= DateTimeOffset.UtcNow)
                return Results.Unauthorized();

            var utente = await conn.QuerySingleOrDefaultAsync<UtenteDb>(
                "SELECT id, username, password_hash, nome_completo, ruolo, attivo FROM utenti WHERE id = @Id;",
                new { Id = storedToken.UtenteId },
                tx);

            if (utente is null || !utente.Attivo)
                return Results.Unauthorized();

            // Revoca il vecchio refresh token
            await conn.ExecuteAsync(
                "UPDATE refresh_tokens SET revocato_il = NOW() WHERE id = @Id;",
                new { storedToken.Id },
                tx);

            // Emette nuovi token
            var (accessToken, expiresAt) = tokenGenerator.GenerateAccessToken(utente);
            var (newRawRefresh, newHashRefresh) = JwtTokenGenerator.GenerateRefreshToken();

            await conn.ExecuteAsync(
                """
                INSERT INTO refresh_tokens (id, utente_id, token_hash, scade_il)
                VALUES (@Id, @UtenteId, @TokenHash, @ScadeIl);
                """,
                new
                {
                    Id = Guid.CreateVersion7(),
                    UtenteId = utente.Id,
                    TokenHash = newHashRefresh,
                    ScadeIl = DateTimeOffset.UtcNow.AddDays(14)
                },
                tx);

            await tx.CommitAsync(ct);

            return Results.Ok(new AuthResponse(
                accessToken,
                newRawRefresh,
                expiresAt,
                utente.Username,
                utente.NomeCompleto,
                utente.Ruolo));
        });

        // 3. PROFILO CORRENTE (Endpoint protetto per testare il JWT)
        group.MapGet("/me", (ClaimsPrincipal user) =>
        {
            return Results.Ok(new
            {
                Id = user.FindFirstValue(ClaimTypes.NameIdentifier),
                Username = user.Identity?.Name,
                NomeCompleto = user.FindFirstValue("nome_completo"),
                Ruolo = user.FindFirstValue(ClaimTypes.Role)
            });
        })
        .RequireAuthorization();

        return app;
    }
}
