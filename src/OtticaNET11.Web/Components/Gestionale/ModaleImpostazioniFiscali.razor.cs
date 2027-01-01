using Microsoft.AspNetCore.Components;
using OtticaNET11.Shared.Features.Contabilita;
using OtticaNET11.Web.Services;

namespace OtticaNET11.Web.Components.Gestionale;

public partial class ModaleImpostazioniFiscali
{
    [Inject] private OtticaApiClient Api { get; set; } = default!;

    [Parameter] public EventCallback OnChiuso { get; set; }
    [Parameter] public EventCallback<string> OnNotifica { get; set; }

    private string RagioneSociale = "Centro Ottico";
    private string PartitaIva = "";
    private string CodiceFiscale = "";
    private string RegimeFiscale = "RF01";
    private string Indirizzo = "";
    private string Cap = "19031";
    private string Comune = "Ameglia";
    private string Provincia = "SP";
    private string? Iban;
    private string? Telefono;
    private string? EmailPec;
    private string StsAmbiente = "COLLAUDO";
    private string? StsUsername;
    private string? StsPassword;
    private string? StsCodiceRegione;
    private string? StsCodiceAsl;
    private string? StsCodiceSsa;
    private string? StsPincode;
    private string StsFrequenzaInvio = "MANUALE";
    private string StsOraInvio = "20:30";

    protected override async Task OnInitializedAsync()
    {
        var dto = await Api.GetImpostazioniCentroAsync();
        RagioneSociale = dto.RagioneSociale;
        PartitaIva = dto.PartitaIva;
        CodiceFiscale = dto.CodiceFiscale;
        RegimeFiscale = dto.RegimeFiscale;
        Indirizzo = dto.Indirizzo;
        Cap = dto.Cap;
        Comune = dto.Comune;
        Provincia = dto.Provincia;
        Iban = dto.Iban;
        Telefono = dto.Telefono;
        EmailPec = dto.EmailPec;
        StsAmbiente = string.IsNullOrWhiteSpace(dto.StsAmbiente) ? "COLLAUDO" : dto.StsAmbiente;
        StsUsername = dto.StsUsername;
        StsPassword = dto.StsPassword;
        StsCodiceRegione = dto.StsCodiceRegione;
        StsCodiceAsl = dto.StsCodiceAsl;
        StsCodiceSsa = dto.StsCodiceSsa;
        StsPincode = dto.StsPincode;
        StsFrequenzaInvio = string.IsNullOrWhiteSpace(dto.StsFrequenzaInvio) ? "MANUALE" : dto.StsFrequenzaInvio;
        StsOraInvio = string.IsNullOrWhiteSpace(dto.StsOraInvio) ? "20:30" : dto.StsOraInvio;
    }

    private async Task Salva()
    {
        var req = new ImpostazioniCentroDto
        {
            RagioneSociale = RagioneSociale.Trim(),
            PartitaIva = PartitaIva.Trim(),
            CodiceFiscale = CodiceFiscale.Trim().ToUpperInvariant(),
            RegimeFiscale = RegimeFiscale,
            Indirizzo = Indirizzo.Trim(),
            Cap = Cap.Trim(),
            Comune = Comune.Trim(),
            Provincia = Provincia.Trim().ToUpperInvariant(),
            Iban = Iban?.Trim().ToUpperInvariant(),
            Telefono = Telefono?.Trim(),
            EmailPec = EmailPec?.Trim(),
            StsAmbiente = StsAmbiente,
            StsUsername = StsUsername?.Trim(),
            StsPassword = StsPassword,
            StsCodiceRegione = StsCodiceRegione?.Trim(),
            StsCodiceAsl = StsCodiceAsl?.Trim(),
            StsCodiceSsa = StsCodiceSsa?.Trim(),
            StsPincode = StsPincode?.Trim(),
            StsFrequenzaInvio = StsFrequenzaInvio,
            StsOraInvio = StsOraInvio.Trim()
        };

        if (await Api.SalvaImpostazioniCentroAsync(req) is not null)
        {
            await OnNotifica.InvokeAsync($"✅ Impostazioni fiscali e STS ({StsAmbiente} — {StsFrequenzaInvio}) salvate.");
            await OnChiuso.InvokeAsync();
        }
    }

    private Task Chiudi() => OnChiuso.InvokeAsync();
}
