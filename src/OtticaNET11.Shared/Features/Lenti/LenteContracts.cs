using OtticaNET11.Shared.Common;

namespace OtticaNET11.Shared.Features.Lenti;

public sealed record RefrazioneLentiDto
{
    public string? Lnrlodsph { get; init; }
    public string? Lnrlossph { get; init; }
    public string? Lnrlodcyl { get; init; }
    public string? Lnrloscyl { get; init; }
    public string? Lnrlodax { get; init; }
    public string? Lnrlosax { get; init; }
}

public sealed record CheratometriaDto
{
    public string? Lnkrodd1 { get; init; }
    public string? Lnkrodd2 { get; init; }
    public string? Lnkrosd1 { get; init; }
    public string? Lnkrosd2 { get; init; }
    public string? Lnkrodax { get; init; }
    public string? Lnkrosax { get; init; }
    public string? Lnkrodsh { get; init; }
    public string? Lnkrossh { get; init; }
}

public sealed record ParametriLacDto
{
    public DateTime? Lacoddt { get; init; }
    public DateTime? Lacosdt { get; init; }
    public string? Lacodmrc { get; init; }
    public string? Lacosmrc { get; init; }
    public string? Lacodtp { get; init; }
    public string? Lacostp { get; init; }
    public string? Lacodrb { get; init; }
    public string? Lacosrb { get; init; }
    public string? Lacodsph { get; init; }
    public string? Lacossph { get; init; }
    public string? Lacodcyl { get; init; }
    public string? Lacoscyl { get; init; }
    public string? Lacodax { get; init; }
    public string? Lacosax { get; init; }
    public string? Lacoddia { get; init; }
    public string? Lacosdia { get; init; }
    public string? Lacodvs { get; init; }
    public string? Lacosvs { get; init; }
    public string? Lacdxnote { get; init; }
    public string? Lacsxnote { get; init; }
}

public sealed record LenteContattoDto : AuditableDto
{
    public int Id { get; init; }
    public int Lnnsk { get; init; }
    public int Codcli { get; init; }
    public DateTime Lndatask { get; init; }
    public RefrazioneLentiDto Refrazione { get; init; } = new();
    public CheratometriaDto Cheratometria { get; init; } = new();
    public ParametriLacDto Lac { get; init; } = new();
}

public sealed record SalvaLenteContattoRequest(
    int Codcli,
    int? Lnnsk,
    DateTime Lndatask,
    RefrazioneLentiDto Refrazione,
    CheratometriaDto Cheratometria,
    ParametriLacDto Lac);
