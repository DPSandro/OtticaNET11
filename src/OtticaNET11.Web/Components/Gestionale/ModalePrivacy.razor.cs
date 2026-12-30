using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using OtticaNET11.Shared.Features.Clienti;
using OtticaNET11.Shared.Features.Privacy;
using OtticaNET11.Web.Services;

namespace OtticaNET11.Web.Components.Gestionale;

public partial class ModalePrivacy
{
    [Inject] private OtticaApiClient Api { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    [Parameter] public ClienteDto Cliente { get; set; } = default!;
    [Parameter] public bool IsTitolare { get; set; }
    [Parameter] public EventCallback OnChiuso { get; set; }
    [Parameter] public EventCallback<bool> OnConsensoAggiornato { get; set; }
    [Parameter] public EventCallback<string> OnNotifica { get; set; }

    private StatoPrivacyClienteDto? Stato;
    private ConsensoPrivacyDto? UltimoConFirma => Stato?.StoricoConsensi.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c.FirmaBase64));
    private bool MostraFirmaTablet;

    private bool ConsensoSanitario = true;
    private bool ConsensoRichiami;
    private bool ConsensoMarketing;
    private string? GenitoreNomeCognome;
    private string? GenitoreCodfis;
    private string ModalitaRaccolta = "Digitale Operatore";
    private string? Note;
    private string MotivoOblio = "Richiesta scritta interessato Art. 17 GDPR";

    protected override async Task OnInitializedAsync() => await RicaricaStatoAsync();

    private async Task RicaricaStatoAsync()
    {
        Stato = await Api.GetStatoPrivacyAsync(Cliente.Codcli);
        if (Stato is not null)
        {
            ConsensoSanitario = Stato.HaConsensoSanitarioValido;
            ConsensoRichiami = Stato.ConsensoRichiamiAttivo;
            ConsensoMarketing = Stato.ConsensoMarketingAttivo;
        }
    }

    private void ApriFirmaTablet() => MostraFirmaTablet = true;

    private async Task SalvaFirmaTablet(RegistraConsensoRequest req)
    {
        MostraFirmaTablet = false;
        var res = await Api.RegistraConsensoAsync(Cliente.Codcli, req);
        if (res is not null)
        {
            await RicaricaStatoAsync();
            await OnConsensoAggiornato.InvokeAsync(req.ConsensoSanitario);
            await OnNotifica.InvokeAsync($"Firma digitale registrata per {Cliente.Cognome} {Cliente.Nome} (SHA-256).");
        }
    }

    private async Task SalvaConsenso()
    {
        if (Stato?.IsMinorenne == true && ConsensoSanitario && string.IsNullOrWhiteSpace(GenitoreNomeCognome))
        {
            await OnNotifica.InvokeAsync("⚠️ Cliente minorenne: inserire Nome e Cognome del genitore/tutore.");
            return;
        }

        var req = new RegistraConsensoRequest(
            "GDPR-SAN-2026.1",
            ConsensoSanitario,
            ConsensoRichiami,
            ConsensoMarketing,
            GenitoreNomeCognome,
            GenitoreCodfis,
            ModalitaRaccolta,
            Note);

        var res = await Api.RegistraConsensoAsync(Cliente.Codcli, req);
        if (res is not null)
        {
            await RicaricaStatoAsync();
            await OnConsensoAggiornato.InvokeAsync(ConsensoSanitario);
            await OnNotifica.InvokeAsync($"Privacy aggiornata per {Cliente.Cognome} {Cliente.Nome}.");
        }
    }

    private async Task StampaModulo()
    {
        await Api.RegistraStampaInformativaAsync(Cliente.Codcli);
        await RicaricaStatoAsync();
        var html = PrivacyPrintHelper.GeneraHtmlInformativa(Cliente, Stato?.IsMinorenne ?? false, GenitoreNomeCognome, GenitoreCodfis);
        try { await JS.InvokeVoidAsync("otticaPrintHtml", html); } catch { }
    }

    private async Task EsportaFascicolo()
    {
        var json = await Api.EsportaFascicoloJsonAsync(Cliente.Codcli);
        if (json is not null)
        {
            await RicaricaStatoAsync();
            try { await JS.InvokeVoidAsync("otticaDownloadFile", $"Fascicolo_Privacy_{Cliente.Codcli}_{Cliente.Cognome}.json", json); } catch { }
            await OnNotifica.InvokeAsync("Fascicolo Art. 20 GDPR esportato in locale.");
        }
    }

    private async Task RichiediOblio()
    {
        var esito = await Api.EseguiOblioAsync(Cliente.Codcli, MotivoOblio);
        if (esito is not null)
        {
            await RicaricaStatoAsync();
            await OnNotifica.InvokeAsync(esito.Messaggio);
        }
    }

    private Task Chiudi() => OnChiuso.InvokeAsync();
}
