namespace OtticaNET11.Shared.Features.Clienti;

using OtticaNET11.Shared.Common;
public sealed record ClienteDto : AuditableDto
{
    public int Codcli { get; init; }
    public DateTime? Dataskcli { get; init; }
    public string? Nome { get; init; }
    public string? Cognome { get; init; }
    public DateOnly? Datanasc { get; init; }
    public string? Codfis { get; init; }
    public bool? Sesso { get; init; }
    public string? Indirizzo { get; init; }
    public string? Citta { get; init; }
    public string? Prov { get; init; }
    public string? Cap { get; init; }
    public string? Tel { get; init; }
    public string? Cel { get; init; }
    public bool FlagPrivacy { get; init; }
}

public sealed record SalvaClienteRequest(
    string Nome,
    string Cognome,
    DateOnly? Datanasc,
    string? Codfis,
    bool? Sesso,
    string? Indirizzo,
    string? Citta,
    string? Prov,
    string? Cap,
    string? Tel,
    string? Cel,
    bool FlagPrivacy);
