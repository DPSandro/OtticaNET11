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
    private string? StsCodiceRegione;
    private string? StsCodiceAsl;
    private string? StsCodiceSsa;
    private string? StsPincode;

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
        StsCodiceRegione = dto.StsCodiceRegione;
        StsCodiceAsl = dto.StsCodiceAsl;
        StsCodiceSsa = dto.StsCodiceSsa;
        StsPincode = dto.StsPincode;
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
            StsCodiceRegione = StsCodiceRegione?.Trim(),
            StsCodiceAsl = StsCodiceAsl?.Trim(),
            StsCodiceSsa = StsCodiceSsa?.Trim(),
            StsPincode = StsPincode?.Trim()
        };

        if (await Api.SalvaImpostazioniCentroAsync(req) is not null)
        {
            await OnNotifica.InvokeAsync("✅ Impostazioni fiscali e STS salvate.");
            await OnChiuso.InvokeAsync();
        }
    }

    private Task Chiudi() => OnChiuso.InvokeAsync();
}
