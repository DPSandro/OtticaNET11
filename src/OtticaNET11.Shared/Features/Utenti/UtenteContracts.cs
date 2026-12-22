namespace OtticaNET11.Shared.Features.Utenti;

using OtticaNET11.Shared.Common;
public sealed record UtenteDto : AuditableDto
{
    public Guid Id { get; init; }
    public string Username { get; init; } = string.Empty;
    public string NomeCompleto { get; init; } = string.Empty;
    public string Ruolo { get; init; } = string.Empty;
    public bool Attivo { get; init; }
}

public sealed record CreaUtenteRequest(
    string Username,
    string Password,
    string NomeCompleto,
    string Ruolo);

public sealed record AggiornaUtenteRequest(
    string NomeCompleto,
    string Ruolo,
    bool Attivo);

public sealed record ResetPasswordRequest(string NuovaPassword);

public sealed record CambiaMiaPasswordRequest(
    string VecchiaPassword,
    string NuovaPassword);
