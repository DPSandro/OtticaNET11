using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace OtticaNET11.Api.Common.Security;

public sealed record UtenteDb(
    Guid Id,
    string Username,
    string PasswordHash,
    string NomeCompleto,
    string Ruolo,
    bool Attivo);

public sealed class JwtTokenGenerator(IConfiguration config)
{
    public (string AccessToken, DateTimeOffset ExpiresAtUtc) GenerateAccessToken(UtenteDb utente)
    {
        var secret = config["Jwt:Secret"]
            ?? throw new InvalidOperationException("Chiave 'Jwt:Secret' mancante nella configurazione.");
        var issuer = config["Jwt:Issuer"] ?? "OtticaNET11.Api";
        var audience = config["Jwt:Audience"] ?? "OtticaNET11.Client";
        var expirationMinutes = int.TryParse(config["Jwt:ExpirationMinutes"], out var m) ? m : 30;

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(expirationMinutes);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, utente.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, utente.Username),
            new Claim("nome_completo", utente.NomeCompleto),
            new Claim(ClaimTypes.Role, utente.Ruolo),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    public static (string RawToken, string TokenHash) GenerateRefreshToken()
    {
        var rawBytes = RandomNumberGenerator.GetBytes(64);
        var rawToken = Convert.ToBase64String(rawBytes);
        return (rawToken, HashRefreshToken(rawToken));
    }

    public static string HashRefreshToken(string rawToken)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexStringLower(hashBytes);
    }
}
