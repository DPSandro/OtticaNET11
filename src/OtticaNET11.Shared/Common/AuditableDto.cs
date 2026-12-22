namespace OtticaNET11.Shared.Common;

public abstract record AuditableDto
{
    public DateTime CreatoIl { get; init; }
    public DateTime? AggiornatoIl { get; init; }
}
