
using Microsoft.AspNetCore.Components;
using OtticaNET11.Shared.Features.Occhiali;
using OtticaNET11.Web.Services;

namespace OtticaNET11.Web.Components.Gestionale;

public partial class FasciaOcchiale
{
    [Inject] private OtticaApiClient Api { get; set; } = default!;

    [Parameter] public int? Codcli { get; set; }
    [Parameter] public bool PuoModificare { get; set; }
    [Parameter] public EventCallback<string> OnNotifica { get; set; }

    private int? _ultimoCodcliCaricato;
    private List<OcchialeDto> Storico = [];
    private int IndiceCorrente = -1;
    private OcchialeDto? SchedaCorrente => IndiceCorrente >= 0 && IndiceCorrente < Storico.Count ? Storico[IndiceCorrente] : null;

    private DateTime Ocdatask = DateTime.Today;
    private string? Ocrlodsph, Ocrlossph, Ocrlodcyl, Ocrloscyl, Ocrlodax, Ocrlosax, Ocrlodadd, Ocrlosadd, Ocrloddp, Ocrlosdp, Ocrlodvs, Ocrlosvs, Ocrldom = "N";
    private string? Ocrvodsph, Ocrvossph, Ocrvodcyl, Ocrvoscyl, Ocrvodax, Ocrvosax, Ocrvodadd, Ocrvosadd, Ocrvoddp, Ocrvosdp, Ocrvodvs, Ocrvosvs;
    private string? Ocrlmntmrc, Ocrlmntmod, Ocrlmntcol, Ocrlmntcal, Ocrllenmrc, Ocrllenmod, Ocrllencol, Ocrllendia, Ocrllentrat, Ocrllenh, Ocrllenlav;
    private string? Ocrvmntmrc, Ocrvmntmod, Ocrvmntcol, Ocrvmntcal, Ocrvlenmrc, Ocrvlenmod, Ocrvlencol, Ocrvlendia, Ocrvlentrat, Ocrvlenh, Ocrvlenlav;
    private string? Oclnote, Ocvnote;

    protected override async Task OnParametersSetAsync()
    {
        if (Codcli != _ultimoCodcliCaricato)
        {
            _ultimoCodcliCaricato = Codcli;
            if (Codcli.HasValue)
            {
                Storico = await Api.GetOcchialiClienteAsync(Codcli.Value);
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
        var o = Storico[idx];
        Ocdatask = o.Ocdatask;
        Ocrlodsph = o.Ocrlodsph; Ocrlossph = o.Ocrlossph; Ocrlodcyl = o.Ocrlodcyl; Ocrloscyl = o.Ocrloscyl;
        Ocrlodax = o.Ocrlodax; Ocrlosax = o.Ocrlosax; Ocrlodadd = o.Ocrlodadd; Ocrlosadd = o.Ocrlosadd;
        Ocrloddp = o.Ocrloddp; Ocrlosdp = o.Ocrlosdp; Ocrlodvs = o.Ocrlodvs; Ocrlosvs = o.Ocrlosvs; Ocrldom = o.Ocrldom ?? "N";
        Ocrvodsph = o.Ocrvodsph; Ocrvossph = o.Ocrvossph; Ocrvodcyl = o.Ocrvodcyl; Ocrvoscyl = o.Ocrvoscyl;
        Ocrvodax = o.Ocrvodax; Ocrvosax = o.Ocrvosax; Ocrvodadd = o.Ocrvodadd; Ocrvosadd = o.Ocrvosadd;
        Ocrvoddp = o.Ocrvoddp; Ocrvosdp = o.Ocrvosdp; Ocrvodvs = o.Ocrvodvs; Ocrvosvs = o.Ocrvosvs;
        Ocrlmntmrc = o.Ocrlmntmrc; Ocrlmntmod = o.Ocrlmntmod; Ocrlmntcol = o.Ocrlmntcol; Ocrlmntcal = o.Ocrlmntcal;
        Ocrllenmrc = o.Ocrllenmrc; Ocrllenmod = o.Ocrllenmod; Ocrllencol = o.Ocrllencol; Ocrllendia = o.Ocrllendia;
        Ocrllentrat = o.Ocrllentrat; Ocrllenh = o.Ocrllenh; Ocrllenlav = o.Ocrllenlav;
        Ocrvmntmrc = o.Ocrvmntmrc; Ocrvmntmod = o.Ocrvmntmod; Ocrvmntcol = o.Ocrvmntcol; Ocrvmntcal = o.Ocrvmntcal;
        Ocrvlenmrc = o.Ocrvlenmrc; Ocrvlenmod = o.Ocrvlenmod; Ocrvlencol = o.Ocrvlencol; Ocrvlendia = o.Ocrvlendia;
        Ocrvlentrat = o.Ocrvlentrat; Ocrvlenh = o.Ocrvlenh; Ocrvlenlav = o.Ocrvlenlav;
        Oclnote = o.Oclnote; Ocvnote = o.Ocvnote;
    }

    private void SchedaPrecedente() { if (IndiceCorrente < Storico.Count - 1) SelezionaIndice(IndiceCorrente + 1); }
    private void SchedaSuccessiva() { if (IndiceCorrente > 0) SelezionaIndice(IndiceCorrente - 1); }

    private void NuovaScheda()
    {
        IndiceCorrente = -1;
        Ocdatask = DateTime.Today;
        Ocrlodsph = Ocrlossph = Ocrlodcyl = Ocrloscyl = Ocrlodax = Ocrlosax = Ocrlodadd = Ocrlosadd = Ocrloddp = Ocrlosdp = Ocrlodvs = Ocrlosvs = null;
        Ocrldom = "N";
        Ocrvodsph = Ocrvossph = Ocrvodcyl = Ocrvoscyl = Ocrvodax = Ocrvosax = Ocrvodadd = Ocrvosadd = Ocrvoddp = Ocrvosdp = Ocrvodvs = Ocrvosvs = null;
        Ocrlmntmrc = Ocrlmntmod = Ocrlmntcol = Ocrlmntcal = Ocrllenmrc = Ocrllenmod = Ocrllencol = Ocrllendia = Ocrllentrat = Ocrllenh = Ocrllenlav = null;
        Ocrvmntmrc = Ocrvmntmod = Ocrvmntcol = Ocrvmntcal = Ocrvlenmrc = Ocrvlenmod = Ocrvlencol = Ocrvlendia = Ocrvlentrat = Ocrvlenh = Ocrvlenlav = null;
        Oclnote = Ocvnote = null;
    }

    private async Task Salva()
    {
        if (!Codcli.HasValue) return;

        var req = new SalvaOcchialeRequest
        {
            Codcli = Codcli.Value,
            Ocnsk = SchedaCorrente?.Ocnsk,
            Ocdatask = Ocdatask,
            Ocrlodsph = Ocrlodsph,
            Ocrlossph = Ocrlossph,
            Ocrlodcyl = Ocrlodcyl,
            Ocrloscyl = Ocrloscyl,
            Ocrlodax = Ocrlodax,
            Ocrlosax = Ocrlosax,
            Ocrlodadd = Ocrlodadd,
            Ocrlosadd = Ocrlosadd,
            Ocrloddp = Ocrloddp,
            Ocrlosdp = Ocrlosdp,
            Ocrlodvs = Ocrlodvs,
            Ocrlosvs = Ocrlosvs,
            Ocrldom = Ocrldom,
            Ocrvodsph = Ocrvodsph,
            Ocrvossph = Ocrvossph,
            Ocrvodcyl = Ocrvodcyl,
            Ocrvoscyl = Ocrvoscyl,
            Ocrvodax = Ocrvodax,
            Ocrvosax = Ocrvosax,
            Ocrvodadd = Ocrvodadd,
            Ocrvosadd = Ocrvosadd,
            Ocrvoddp = Ocrvoddp,
            Ocrvosdp = Ocrvosdp,
            Ocrvodvs = Ocrvodvs,
            Ocrvosvs = Ocrvosvs,
            Ocrlmntmrc = Ocrlmntmrc,
            Ocrlmntmod = Ocrlmntmod,
            Ocrlmntcol = Ocrlmntcol,
            Ocrlmntcal = Ocrlmntcal,
            Ocrllenmrc = Ocrllenmrc,
            Ocrllenmod = Ocrllenmod,
            Ocrllencol = Ocrllencol,
            Ocrllendia = Ocrllendia,
            Ocrllentrat = Ocrllentrat,
            Ocrllenh = Ocrllenh,
            Ocrllenlav = Ocrllenlav,
            Ocrvmntmrc = Ocrvmntmrc,
            Ocrvmntmod = Ocrvmntmod,
            Ocrvmntcol = Ocrvmntcol,
            Ocrvmntcal = Ocrvmntcal,
            Ocrvlenmrc = Ocrvlenmrc,
            Ocrvlenmod = Ocrvlenmod,
            Ocrvlencol = Ocrvlencol,
            Ocrvlendia = Ocrvlendia,
            Ocrvlentrat = Ocrvlentrat,
            Ocrvlenh = Ocrvlenh,
            Ocrvlenlav = Ocrvlenlav,
            Oclnote = Oclnote,
            Ocvnote = Ocvnote
        };

        var salvata = SchedaCorrente is not null
            ? await Api.AggiornaOcchialeAsync(SchedaCorrente.Id, req)
            : await Api.CreaOcchialeAsync(req);

        if (salvata is not null)
        {
            Storico = await Api.GetOcchialiClienteAsync(Codcli.Value);
            var nuovoIdx = Storico.FindIndex(x => x.Id == salvata.Id);
            SelezionaIndice(nuovoIdx >= 0 ? nuovoIdx : 0);
            await OnNotifica.InvokeAsync($"Scheda Occhiali #{salvata.Ocnsk} salvata.");
        }
        else
        {
            await OnNotifica.InvokeAsync("Errore durante il salvataggio della scheda occhiali.");
        }
    }
}
