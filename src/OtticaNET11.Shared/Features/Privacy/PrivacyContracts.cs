namespace OtticaNET11.Shared.Features.Privacy;

public sealed record ConsensoPrivacyDto
{
    public int Id { get; init; }
    public int Codcli { get; init; }
    public string VersioneInformativa { get; init; } = "GDPR-SAN-2026.1";
    public DateTime DataConsenso { get; init; }
    public bool ConsensoSanitario { get; init; }
    public bool ConsensoRichiami { get; init; }
    public bool ConsensoMarketing { get; init; }
    public string? GenitoreNomeCognome { get; init; }
    public string? GenitoreCodfis { get; init; }
    public string ModalitaRaccolta { get; init; } = "Firma Digitale iPad";
    public string OperatoreUsername { get; init; } = "";
    public string? Note { get; init; }
    public string? FirmaBase64 { get; init; }
    public string? ImprontaSha256 { get; init; }
}

public sealed record AuditPrivacyDto
{
    public int Id { get; init; }
    public DateTime DataOra { get; init; }
    public string OperatoreUsername { get; init; } = "";
    public int Codcli { get; init; }
    public string Azione { get; init; } = "";
    public string? Dettagli { get; init; }
}

public sealed record StatoPrivacyClienteDto
{
    public int Codcli { get; init; }
    public bool IsMinorenne { get; init; }
    public bool HaConsensoSanitarioValido { get; init; }
    public bool ConsensoRichiamiAttivo { get; init; }
    public bool ConsensoMarketingAttivo { get; init; }
    public DateTime? UltimaAttivitaClinica { get; init; }
    public DateTime? ScadenzaObbligoMdr10Anni { get; init; }
    public bool BloccoOblioMdrAttivo { get; init; }
    public List<ConsensoPrivacyDto> StoricoConsensi { get; init; } = [];
    public List<AuditPrivacyDto> RegistroAudit { get; init; } = [];
}

public sealed record RegistraConsensoRequest(
    string VersioneInformativa,
    bool ConsensoSanitario,
    bool ConsensoRichiami,
    bool ConsensoMarketing,
    string? GenitoreNomeCognome,
    string? GenitoreCodfis,
    string ModalitaRaccolta,
    string? Note,
    string? FirmaBase64 = null);

public sealed record RichiestaOblioRequest(
    string MotivoRichiesta);

public sealed record EsitoOblioDto(
    bool Eseguito,
    string Messaggio,
    DateTime? ScadenzaVincoloMdr);
