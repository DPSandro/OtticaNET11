using Microsoft.AspNetCore.Components;
using OtticaNET11.Shared.Features.Utenti;
using OtticaNET11.Shared.Security;
using OtticaNET11.Web.Services;

namespace OtticaNET11.Web.Components.Gestionale;

public partial class ModaleOperatori
{
    [Inject] private OtticaApiClient Api { get; set; } = default!;

    [Parameter] public bool IsTitolare { get; set; }
    [Parameter] public EventCallback OnChiuso { get; set; }

    private List<UtenteDto> Operatori = [];
    private string NuovoUsername = "";
    private string NuovoNome = "";
    private string NuovoRuolo = Ruoli.Ottico;
    private string NuovaPassword = "";

    private UtenteDto? OperatorePerReset;
    private string PasswordReset = "";

    private string MiaVecchiaPwd = "";
    private string MiaNuovaPwd = "";
    private string? Messaggio;

    protected override async Task OnInitializedAsync()
    {
        if (IsTitolare)
            Operatori = await Api.GetUtentiAsync();
    }

    private async Task CreaOperatore()
    {
        Messaggio = null;
        var req = new CreaUtenteRequest(NuovoUsername, NuovaPassword, NuovoNome, NuovoRuolo);
        var (ok, err) = await Api.CreaUtenteAsync(req);
        if (ok)
        {
            NuovoUsername = NuovoNome = NuovaPassword = "";
            Operatori = await Api.GetUtentiAsync();
            Messaggio = "✅ Operatore creato con successo.";
        }
        else
        {
            Messaggio = $"⚠️ Errore creazione: {err}";
        }
    }

    private async Task ToggleAttivo(UtenteDto u)
    {
        Messaggio = null;
        var req = new AggiornaUtenteRequest(u.NomeCompleto, u.Ruolo, !u.Attivo);
        if (await Api.AggiornaUtenteAsync(u.Id, req))
        {
            Operatori = await Api.GetUtentiAsync();
            Messaggio = $"✅ Stato di {u.Username} aggiornato.";
        }
        else
        {
            Messaggio = "⚠️ Impossibile modificare questo operatore (non puoi disattivare te stesso).";
        }
    }

    private void SelezionaPerReset(UtenteDto u)
    {
        OperatorePerReset = u;
        PasswordReset = "";
        Messaggio = null;
    }

    private async Task ConfermaResetPassword()
    {
        if (OperatorePerReset is null) return;
        if (await Api.ResetPasswordUtenteAsync(OperatorePerReset.Id, PasswordReset))
        {
            Messaggio = $"✅ Password di {OperatorePerReset.Username} reimpostata.";
            OperatorePerReset = null;
            PasswordReset = "";
        }
        else
        {
            Messaggio = "⚠️ La nuova password deve contenere almeno 8 caratteri.";
        }
    }

    private async Task CambiaMiaPassword()
    {
        Messaggio = null;
        if (await Api.CambiaMiaPasswordAsync(MiaVecchiaPwd, MiaNuovaPwd))
        {
            MiaVecchiaPwd = MiaNuovaPwd = "";
            Messaggio = "✅ La tua password personale è stata aggiornata.";
        }
        else
        {
            Messaggio = "⚠️ Password attuale errata o nuova password inferiore a 8 caratteri.";
        }
    }

    private Task Chiudi() => OnChiuso.InvokeAsync();
}
