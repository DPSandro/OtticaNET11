namespace OtticaNET11.Shared.Features.Clienti;

public sealed record ClienteDto
{
    public int Codcli { get; init; }
    public DateTime Dataskcli { get; init; }
    public string Nome { get; init; } = string.Empty;
    public string Cognome { get; init; } = string.Empty;
    public DateOnly? Datanasc { get; init; }
    public string? CodFis { get; init; }
    public string? Indirizzo { get; init; }
    public string? Cap { get; init; }
    public string? Citta { get; init; }
    public string? Prov { get; init; }
    public string? Telefono { get; init; }
    public string? Email { get; init; }
}

public sealed record SalvaClienteRequest(
    string Nome,
    string Cognome,
    DateOnly? Datanasc,
    string? CodFis,
    string? Indirizzo,
    string? Cap,
    string? Citta,
    string? Prov,
    string? Telefono,
    string? Email);
