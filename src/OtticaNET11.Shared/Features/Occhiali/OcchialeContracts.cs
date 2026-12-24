using OtticaNET11.Shared.Common;

namespace OtticaNET11.Shared.Features.Occhiali;

public sealed record OcchialeDto : AuditableDto
{
    public int Id { get; init; }
    public int Codcli { get; init; }
    public int Ocnsk { get; init; }
    public DateTime Ocdatask { get; init; }

    // --- Refrazione Lontano (OD / OS) ---
    public string? Ocrlodsph { get; init; }
    public string? Ocrlossph { get; init; }
    public string? Ocrlodcyl { get; init; }
    public string? Ocrloscyl { get; init; }
    public string? Ocrlodax { get; init; }
    public string? Ocrlosax { get; init; }
    public string? Ocrlodadd { get; init; }
    public string? Ocrlosadd { get; init; }
    public string? Ocrloddp { get; init; }
    public string? Ocrlosdp { get; init; }
    public string? Ocrlodvs { get; init; }
    public string? Ocrlosvs { get; init; }
    public string? Ocrldom { get; init; }

    // --- Refrazione Vicino (OD / OS) ---
    public string? Ocrvodsph { get; init; }
    public string? Ocrvossph { get; init; }
    public string? Ocrvodcyl { get; init; }
    public string? Ocrvoscyl { get; init; }
    public string? Ocrvodax { get; init; }
    public string? Ocrvosax { get; init; }
    public string? Ocrvodadd { get; init; }
    public string? Ocrvosadd { get; init; }
    public string? Ocrvoddp { get; init; }
    public string? Ocrvosdp { get; init; }
    public string? Ocrvodvs { get; init; }
    public string? Ocrvosvs { get; init; }

    // --- Montatura e Lenti Lontano ---
    public string? Ocrlmntmrc { get; init; }
    public string? Ocrlmntmod { get; init; }
    public string? Ocrlmntcol { get; init; }
    public string? Ocrlmntcal { get; init; }
    public string? Ocrllenmrc { get; init; }
    public string? Ocrllenmod { get; init; }
    public string? Ocrllencol { get; init; }
    public string? Ocrllendia { get; init; }
    public string? Ocrllentrat { get; init; }
    public string? Ocrllenh { get; init; }
    public string? Ocrllenlav { get; init; }

    // --- Montatura e Lenti Vicino ---
    public string? Ocrvmntmrc { get; init; }
    public string? Ocrvmntmod { get; init; }
    public string? Ocrvmntcol { get; init; }
    public string? Ocrvmntcal { get; init; }
    public string? Ocrvlenmrc { get; init; }
    public string? Ocrvlenmod { get; init; }
    public string? Ocrvlencol { get; init; }
    public string? Ocrvlendia { get; init; }
    public string? Ocrvlentrat { get; init; }
    public string? Ocrvlenh { get; init; }
    public string? Ocrvlenlav { get; init; }

    // --- Note ---
    public string? Oclnote { get; init; }
    public string? Ocvnote { get; init; }
}

public sealed record SalvaOcchialeRequest
{
    public int Codcli { get; init; }
    public int? Ocnsk { get; init; }
    public DateTime? Ocdatask { get; init; }

    // --- Refrazione Lontano (OD / OS) ---
    public string? Ocrlodsph { get; init; }
    public string? Ocrlossph { get; init; }
    public string? Ocrlodcyl { get; init; }
    public string? Ocrloscyl { get; init; }
    public string? Ocrlodax { get; init; }
    public string? Ocrlosax { get; init; }
    public string? Ocrlodadd { get; init; }
    public string? Ocrlosadd { get; init; }
    public string? Ocrloddp { get; init; }
    public string? Ocrlosdp { get; init; }
    public string? Ocrlodvs { get; init; }
    public string? Ocrlosvs { get; init; }
    public string? Ocrldom { get; init; }

    // --- Refrazione Vicino (OD / OS) ---
    public string? Ocrvodsph { get; init; }
    public string? Ocrvossph { get; init; }
    public string? Ocrvodcyl { get; init; }
    public string? Ocrvoscyl { get; init; }
    public string? Ocrvodax { get; init; }
    public string? Ocrvosax { get; init; }
    public string? Ocrvodadd { get; init; }
    public string? Ocrvosadd { get; init; }
    public string? Ocrvoddp { get; init; }
    public string? Ocrvosdp { get; init; }
    public string? Ocrvodvs { get; init; }
    public string? Ocrvosvs { get; init; }

    // --- Montatura e Lenti Lontano ---
    public string? Ocrlmntmrc { get; init; }
    public string? Ocrlmntmod { get; init; }
    public string? Ocrlmntcol { get; init; }
    public string? Ocrlmntcal { get; init; }
    public string? Ocrllenmrc { get; init; }
    public string? Ocrllenmod { get; init; }
    public string? Ocrllencol { get; init; }
    public string? Ocrllendia { get; init; }
    public string? Ocrllentrat { get; init; }
    public string? Ocrllenh { get; init; }
    public string? Ocrllenlav { get; init; }

    // --- Montatura e Lenti Vicino ---
    public string? Ocrvmntmrc { get; init; }
    public string? Ocrvmntmod { get; init; }
    public string? Ocrvmntcol { get; init; }
    public string? Ocrvmntcal { get; init; }
    public string? Ocrvlenmrc { get; init; }
    public string? Ocrvlenmod { get; init; }
    public string? Ocrvlencol { get; init; }
    public string? Ocrvlendia { get; init; }
    public string? Ocrvlentrat { get; init; }
    public string? Ocrvlenh { get; init; }
    public string? Ocrvlenlav { get; init; }

    // --- Note ---
    public string? Oclnote { get; init; }
    public string? Ocvnote { get; init; }
}
