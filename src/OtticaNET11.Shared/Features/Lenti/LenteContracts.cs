using OtticaNET11.Shared.Common;

namespace OtticaNET11.Shared.Features.Lenti;

public sealed record RefrazioneLentiDto(
    string? Lnrlodsph, string? Lnrlossph,
    string? Lnrlodcyl, string? Lnrloscyl,
    string? Lnrlodax, string? Lnrlosax);

public sealed record CheratometriaDto(
    string? Lnkrodd1, string? Lnkrodd2,
    string? Lnkrosd1, string? Lnkrosd2,
    string? Lnkrodax, string? Lnkrosax,
    string? Lnkrodsh, string? Lnkrossh);

public sealed record ParametriLacDto(
    DateTime? Lacoddt, DateTime? Lacosdt,
    string? Lacodmrc, string? Lacosmrc,
    string? Lacodtp, string? Lacostp,
    string? Lacodrb, string? Lacosrb,
    string? Lacodsph, string? Lacossph,
    string? Lacodcyl, string? Lacoscyl,
    string? Lacodax, string? Lacosax,
    string? Lacoddia, string? Lacosdia,
    string? Lacodvs, string? Lacosvs,
    string? Lacdxnote, string? Lacsxnote);

public sealed record LenteContattoDto : AuditableDto
{
    public int Id { get; init; }
    public int Lnnsk { get; init; }
    public int Codcli { get; init; }
    public DateTime Lndatask { get; init; }
    public RefrazioneLentiDto Refrazione { get; init; } = new(null, null, null, null, null, null);
    public CheratometriaDto Cheratometria { get; init; } = new(null, null, null, null, null, null, null, null);
    public ParametriLacDto Lac { get; init; } = new(null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null);
}

public sealed record SalvaLenteContattoRequest(
    int Codcli,
    int Lnnsk,
    DateTime Lndatask,
    RefrazioneLentiDto Refrazione,
    CheratometriaDto Cheratometria,
    ParametriLacDto Lac);

