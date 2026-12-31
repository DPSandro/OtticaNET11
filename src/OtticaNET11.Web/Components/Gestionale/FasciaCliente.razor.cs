using Microsoft.AspNetCore.Components;
using OtticaNET11.Shared.Features.Clienti;
using OtticaNET11.Web.Services;

namespace OtticaNET11.Web.Components.Gestionale;

public partial class FasciaCliente
{
    [Inject] private OtticaApiClient Api { get; set; } = default!;

    [Parameter] public ClienteDto? ClienteCorrente { get; set; }
    [Parameter] public bool IsTitolare { get; set; }
    [Parameter] public EventCallback<ClienteDto?> OnClienteSelezionato { get; set; }
    [Parameter] public EventCallback<string> OnNotifica { get; set; }

    private int? Codcli;
    private DateTime DataSkCli = DateTime.Today;
    private string Nome = "";
    private string Cognome = "";
    private DateOnly? DataNasc;
    private string? Codfis;
    private bool SessoMaschile;
    private string? Indirizzo;
    private string? Citta;
    private string? Prov;
    private string? Cap;
    private string? Tel;
    private string? Cel;
    private bool FlagPrivacy;

    private bool MostraRicerca;
    private bool MostraPrivacy;
    private bool MostraFatturazione;
    private string FiltroRicerca = "";
    private List<ClienteDto> RisultatiRicerca = [];

    protected override void OnParametersSet()
    {
        if (ClienteCorrente is not null && ClienteCorrente.Codcli != Codcli)
        {
            PopolaCampi(ClienteCorrente);
        }
    }

    private void PopolaCampi(ClienteDto c)
    {
        Codcli = c.Codcli;
        DataSkCli = c.Dataskcli ?? DateTime.Today;
        Nome = c.Nome ?? "";
        Cognome = c.Cognome ?? "";
        DataNasc = c.Datanasc;
        Codfis = c.Codfis;
        SessoMaschile = c.Sesso ?? false;
        Indirizzo = c.Indirizzo;
        Citta = c.Citta;
        Prov = c.Prov;
        Cap = c.Cap;
        Tel = c.Tel;
        Cel = c.Cel;
        FlagPrivacy = c.FlagPrivacy;
    }

    private async Task NuovoCliente()
    {
        Codcli = null;
        DataSkCli = DateTime.Today;
        Nome = "";
        Cognome = "";
        DataNasc = null;
        Codfis = null;
        SessoMaschile = false;
        Indirizzo = null;
        Citta = null;
        Prov = null;
        Cap = null;
        Tel = null;
        Cel = null;
        FlagPrivacy = false;
        await OnClienteSelezionato.InvokeAsync(null);
        await OnNotifica.InvokeAsync("Nuova scheda anagrafica pronta.");
    }

    private async Task OnIdChanged(ChangeEventArgs e)
    {
        if (int.TryParse(e.Value?.ToString(), out var idCercato) && idCercato >= 0)
        {
            var trovato = await Api.GetClienteAsync(idCercato);
            if (trovato is not null)
            {
                PopolaCampi(trovato);
                await OnClienteSelezionato.InvokeAsync(trovato);
            }
            else
            {
                await OnNotifica.InvokeAsync($"Cliente ID {idCercato} non trovato.");
            }
        }
    }

    private async Task ApriRicerca()
    {
        FiltroRicerca = Cognome;
        MostraRicerca = true;
        await CercaAsync();
    }

    private async Task CercaAsync()
    {
        RisultatiRicerca = await Api.CercaClientiAsync(FiltroRicerca);
    }

    private async Task SelezionaDaLista(ClienteDto c)
    {
        MostraRicerca = false;
        PopolaCampi(c);
        await OnClienteSelezionato.InvokeAsync(c);
    }

    private async Task Salva()
    {
        if (string.IsNullOrWhiteSpace(Nome) || string.IsNullOrWhiteSpace(Cognome))
        {
            await OnNotifica.InvokeAsync("Inserire almeno Cognome e Nome.");
            return;
        }

        var req = new SalvaClienteRequest(
            Nome: Nome.Trim(),
            Cognome: Cognome.Trim(),
            Datanasc: DataNasc,
            Codfis: Codfis?.Trim().ToUpperInvariant(),
            Sesso: SessoMaschile,
            Indirizzo: Indirizzo?.Trim(),
            Citta: Citta?.Trim(),
            Prov: Prov?.Trim().ToUpperInvariant(),
            Cap: Cap?.Trim(),
            Tel: Tel?.Trim(),
            Cel: Cel?.Trim(),
            FlagPrivacy: FlagPrivacy);

        ClienteDto? salvato = Codcli.HasValue
            ? await Api.AggiornaClienteAsync(Codcli.Value, req)
            : await Api.CreaClienteAsync(req);

        if (salvato is not null)
        {
            PopolaCampi(salvato);
            await OnClienteSelezionato.InvokeAsync(salvato);
            await OnNotifica.InvokeAsync($"Cliente {salvato.Cognome} {salvato.Nome} (ID {salvato.Codcli}) salvato.");
        }
        else
        {
            await OnNotifica.InvokeAsync("Errore durante il salvataggio del cliente.");
        }
    }

    private async Task Elimina()
    {
        if (!Codcli.HasValue) return;
        if (await Api.EliminaClienteAsync(Codcli.Value))
        {
            await NuovoCliente();
            await OnNotifica.InvokeAsync("Cliente eliminato.");
        }
    }
}
