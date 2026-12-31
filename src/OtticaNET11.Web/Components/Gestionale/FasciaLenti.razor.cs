using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using OtticaNET11.Shared.Features.Clienti;
using OtticaNET11.Shared.Features.Lenti;
using OtticaNET11.Web.Services;

namespace OtticaNET11.Web.Components.Gestionale;

public partial class FasciaLenti
{
    [Inject] private OtticaApiClient Api { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    [Parameter] public ClienteDto? Cliente { get; set; }
    [Parameter] public bool PuoModificare { get; set; }
    [Parameter] public EventCallback<string> OnNotifica { get; set; }

    private int? Codcli => Cliente?.Codcli;
    private int? _ultimoCodcliCaricato;
    private List<LenteContattoDto> Storico = [];
    private int IndiceCorrente = -1;
    private LenteContattoDto? SchedaCorrente => IndiceCorrente >= 0 && IndiceCorrente < Storico.Count ? Storico[IndiceCorrente] : null;

    private DateTime Lndatask = DateTime.Today;
    private string? Lnrlodsph, Lnrlossph, Lnrlodcyl, Lnrloscyl, Lnrlodax, Lnrlosax;
    private string? Lnkrodd1, Lnkrodd2, Lnkrosd1, Lnkrosd2, Lnkrodax, Lnkrosax, Lnkrodsh, Lnkrossh;
    private DateTime? Lacoddt, Lacosdt;
    private string? Lacodmrc, Lacosmrc, Lacodtp, Lacostp, Lacodrb, Lacosrb, Lacodsph, Lacossph;
    private string? Lacodcyl, Lacoscyl, Lacodax, Lacosax, Lacoddia, Lacosdia, Lacodvs, Lacosvs, Lacdxnote, Lacsxnote;

    protected override async Task OnParametersSetAsync()
    {
        if (Codcli != _ultimoCodcliCaricato)
        {
            _ultimoCodcliCaricato = Codcli;
            if (Codcli.HasValue)
            {
                Storico = await Api.GetLentiClienteAsync(Codcli.Value);
                if (Storico.Count > 0) SelezionaIndice(0);
                else NuovaScheda();
            }
            else
            {
                Storico = [];
                NuovaScheda();
            }
        }
    }

    private void SelezionaIndice(int idx)
    {
        IndiceCorrente = idx;
        var s = Storico[idx];
        Lndatask = s.Lndatask;
        Lnrlodsph = s.Refrazione.Lnrlodsph; Lnrlossph = s.Refrazione.Lnrlossph;
        Lnrlodcyl = s.Refrazione.Lnrlodcyl; Lnrloscyl = s.Refrazione.Lnrloscyl;
        Lnrlodax = s.Refrazione.Lnrlodax; Lnrlosax = s.Refrazione.Lnrlosax;
        Lnkrodd1 = s.Cheratometria.Lnkrodd1; Lnkrodd2 = s.Cheratometria.Lnkrodd2;
        Lnkrosd1 = s.Cheratometria.Lnkrosd1; Lnkrosd2 = s.Cheratometria.Lnkrosd2;
        Lnkrodax = s.Cheratometria.Lnkrodax; Lnkrosax = s.Cheratometria.Lnkrosax;
        Lnkrodsh = s.Cheratometria.Lnkrodsh; Lnkrossh = s.Cheratometria.Lnkrossh;
        Lacoddt = s.Lac.Lacoddt; Lacosdt = s.Lac.Lacosdt;
        Lacodmrc = s.Lac.Lacodmrc; Lacosmrc = s.Lac.Lacosmrc;
        Lacodtp = s.Lac.Lacodtp; Lacostp = s.Lac.Lacostp;
        Lacodrb = s.Lac.Lacodrb; Lacosrb = s.Lac.Lacosrb;
        Lacodsph = s.Lac.Lacodsph; Lacossph = s.Lac.Lacossph;
        Lacodcyl = s.Lac.Lacodcyl; Lacoscyl = s.Lac.Lacoscyl;
        Lacodax = s.Lac.Lacodax; Lacosax = s.Lac.Lacosax;
        Lacoddia = s.Lac.Lacoddia; Lacosdia = s.Lac.Lacosdia;
        Lacodvs = s.Lac.Lacodvs; Lacosvs = s.Lac.Lacosvs;
        Lacdxnote = s.Lac.Lacdxnote; Lacsxnote = s.Lac.Lacsxnote;
    }

    private void SchedaPrecedente() { if (IndiceCorrente < Storico.Count - 1) SelezionaIndice(IndiceCorrente + 1); }
    private void SchedaSuccessiva() { if (IndiceCorrente > 0) SelezionaIndice(IndiceCorrente - 1); }

    private void NuovaScheda()
    {
        IndiceCorrente = -1;
        Lndatask = DateTime.Today;
        Lnrlodsph = Lnrlossph = Lnrlodcyl = Lnrloscyl = Lnrlodax = Lnrlosax = null;
        Lnkrodd1 = Lnkrodd2 = Lnkrosd1 = Lnkrosd2 = Lnkrodax = Lnkrosax = Lnkrodsh = Lnkrossh = null;
        Lacoddt = Lacosdt = null;
        Lacodmrc = Lacosmrc = Lacodtp = Lacostp = Lacodrb = Lacosrb = Lacodsph = Lacossph = null;
        Lacodcyl = Lacoscyl = Lacodax = Lacosax = Lacoddia = Lacosdia = Lacodvs = Lacosvs = Lacdxnote = Lacsxnote = null;
    }

    private async Task Salva()
    {
        if (!Codcli.HasValue) return;

        var req = new SalvaLenteContattoRequest(
            Codcli: Codcli.Value,
            Lnnsk: SchedaCorrente?.Lnnsk,
            Lndatask: Lndatask,
            Refrazione: new() { Lnrlodsph = Lnrlodsph, Lnrlossph = Lnrlossph, Lnrlodcyl = Lnrlodcyl, Lnrloscyl = Lnrloscyl, Lnrlodax = Lnrlodax, Lnrlosax = Lnrlosax },
            Cheratometria: new() { Lnkrodd1 = Lnkrodd1, Lnkrodd2 = Lnkrodd2, Lnkrosd1 = Lnkrosd1, Lnkrosd2 = Lnkrosd2, Lnkrodax = Lnkrodax, Lnkrosax = Lnkrosax, Lnkrodsh = Lnkrodsh, Lnkrossh = Lnkrossh },
            Lac: new()
            {
                Lacoddt = Lacoddt, Lacosdt = Lacosdt, Lacodmrc = Lacodmrc, Lacosmrc = Lacosmrc,
                Lacodtp = Lacodtp, Lacostp = Lacostp, Lacodrb = Lacodrb, Lacosrb = Lacosrb,
                Lacodsph = Lacodsph, Lacossph = Lacossph, Lacodcyl = Lacodcyl, Lacoscyl = Lacoscyl,
                Lacodax = Lacodax, Lacosax = Lacosax, Lacoddia = Lacoddia, Lacosdia = Lacosdia,
                Lacodvs = Lacodvs, Lacosvs = Lacosvs, Lacdxnote = Lacdxnote, Lacsxnote = Lacsxnote
            });

        var salvata = SchedaCorrente is not null
            ? await Api.AggiornaLenteAsync(SchedaCorrente.Id, req)
            : await Api.CreaLenteAsync(req);

        if (salvata is not null)
        {
            Storico = await Api.GetLentiClienteAsync(Codcli.Value);
            var nuovoIdx = Storico.FindIndex(x => x.Id == salvata.Id);
            SelezionaIndice(nuovoIdx >= 0 ? nuovoIdx : 0);
            await OnNotifica.InvokeAsync($"Scheda L.A.C. #{salvata.Lnnsk} salvata.");
        }
        else
        {
            await OnNotifica.InvokeAsync("Errore durante il salvataggio della scheda L.A.C.");
        }
    }

    private async Task StampaScheda()
    {
        if (Cliente is null || SchedaCorrente is null) return;
        var html = SchedaPrintHelper.GeneraHtmlLenti(Cliente, SchedaCorrente);
        try { await JS.InvokeVoidAsync("otticaPrintHtml", html); } catch { }
    }
}
