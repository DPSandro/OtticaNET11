using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using OtticaNET11.Shared.Features.Contabilita;
using OtticaNET11.Web.Services;

namespace OtticaNET11.Web.Components.Gestionale;

public partial class ModaleInvioMassivoTs
{
    [Inject] private OtticaApiClient Api { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    [Parameter] public EventCallback OnChiuso { get; set; }
    [Parameter] public EventCallback<string> OnNotifica { get; set; }

    private List<VoceCodaTsDto> Coda = [];
    private readonly HashSet<int> SelezionateIds = [];
    private bool InvioInCorso;

    private decimal TotaleSelezionato => Coda.Where(x => SelezionateIds.Contains(x.Id)).Sum(x => x.TotaleDocumento);

    protected override async Task OnInitializedAsync() => await RicaricaCodaAsync();

    private async Task RicaricaCodaAsync()
    {
        Coda = await Api.GetCodaTs730Async();
        SelezionaTuttePronte();
    }

    private void SelezionaTuttePronte()
    {
        SelezionateIds.Clear();
        foreach (var v in Coda.Where(x => x.StatoTs is "DA_INVIARE" or "ERRORE_INVIO" or "ERRORE_RETE"
                                          && !string.IsNullOrWhiteSpace(x.ClienteCodfis)
                                          && x.ClienteCodfis.Trim().Length == 16))
        {
            SelezionateIds.Add(v.Id);
        }
    }

    private void DeselezionaTutte() => SelezionateIds.Clear();

    private void ToggleSelezione(int id, bool checkedVal)
    {
        if (checkedVal) SelezionateIds.Add(id);
        else SelezionateIds.Remove(id);
    }

    private async Task InviaLottoSelezionato()
    {
        if (SelezionateIds.Count == 0) return;
        InvioInCorso = true;
        try
        {
            var esito = await Api.InviaLottoTs730Async([.. SelezionateIds]);
            if (esito is not null)
            {
                try { await JS.InvokeVoidAsync("otticaDownloadFile", $"TS730_LOTTO_{DateTime.Now:yyyyMMdd_HHmm}.xml", esito.TracciatoXmlGenerato); } catch { }
                await OnNotifica.InvokeAsync(esito.Messaggio);
                await RicaricaCodaAsync();
            }
        }
        finally
        {
            InvioInCorso = false;
        }
    }

    private async Task VerificaEsito(int docId)
    {
        var esito = await Api.VerificaEsitoTs730Async(docId);
        if (esito is not null)
        {
            await OnNotifica.InvokeAsync(esito.Messaggio);
            await RicaricaCodaAsync();
        }
    }

    private async Task ScaricaPdf(VoceCodaTsDto v)
    {
        var bytes = await Api.ScaricaRicevutaTsPdfAsync(v.Id);
        if (bytes is not null)
        {
            var b64 = Convert.ToBase64String(bytes);
            try { await JS.InvokeVoidAsync("otticaDownloadBase64Pdf", $"Ricevuta_MEF_{v.Anno}_{v.Numero:00000}.pdf", b64); } catch { }
            await OnNotifica.InvokeAsync("📄 Ricevuta ufficiale PDF scaricata.");
        }
    }

    private Task Chiudi() => OnChiuso.InvokeAsync();
}
