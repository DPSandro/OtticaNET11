using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using OtticaNET11.Shared.Features.Clienti;
using OtticaNET11.Shared.Features.Contabilita;
using OtticaNET11.Web.Services;

namespace OtticaNET11.Web.Components.Gestionale;

public partial class ModaleFatturazione
{
    [Inject] private OtticaApiClient Api { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    [Parameter] public ClienteDto Cliente { get; set; } = default!;
    [Parameter] public EventCallback OnChiuso { get; set; }
    [Parameter] public EventCallback<string> OnNotifica { get; set; }

    private sealed class RigaEditable
    {
        public string Descrizione { get; set; } = "Occhiale da vista completo dispositivo medico CE";
        public decimal Quantita { get; set; } = 1m;
        public decimal PrezzoUnitario { get; set; }
        public decimal AliquotaIva { get; set; } = 4m;
        public string CodiceSpesaTs { get; set; } = "AD";
        public bool DispositivoMedicoCe { get; set; } = true;
    }

    private string TipoDocumento = "FATTURA_SAN_TS";
    private DateOnly DataEmissione = DateOnly.FromDateTime(DateTime.Today);
    private string MetodoPagamento = "MP08";
    private bool PagatoTracciabile = true;
    private bool OpposizioneTs;
    private string? PartitaIvaCliente;
    private string? CodiceSdiCliente = "0000000";
    private string? PecCliente;

    private List<RigaEditable> Righe = [new()];
    private List<DocumentoFiscaleDto> Storico = [];

    private decimal TotaleCalcolato => Righe.Sum(r => Math.Round(r.Quantita * r.PrezzoUnitario * (1 + r.AliquotaIva / 100m), 2, MidpointRounding.AwayFromZero));

    protected override async Task OnInitializedAsync()
    {
        Storico = await Api.GetDocumentiClienteAsync(Cliente.Codcli);
    }

    private void AggiornaTracciabilita() => PagatoTracciabile = MetodoPagamento != "MP01";

    private void AggiungiRiga() => Righe.Add(new RigaEditable { Descrizione = "Lenti oftalmiche correttive dispositivo medico CE" });

    private async Task PrecompilaDaClinica()
    {
        var occhiali = await Api.GetOcchialiClienteAsync(Cliente.Codcli);
        var ultimo = occhiali.FirstOrDefault();
        if (ultimo is not null)
        {
            Righe.Clear();
            var desc = $"Occhiale da vista su misura CE - Mont. {ultimo.Ocrlmntmrc} {ultimo.Ocrlmntmod} - Lenti {ultimo.Ocrllenmrc} {ultimo.Ocrllenmod}".Trim();
            Righe.Add(new RigaEditable { Descrizione = desc, AliquotaIva = 4m, CodiceSpesaTs = "AD", DispositivoMedicoCe = true });
            await OnNotifica.InvokeAsync("Riga precompilata dall'ultima scheda occhiali.");
        }
    }

    private async Task Emetti()
    {
        var righeValide = Righe.Where(r => !string.IsNullOrWhiteSpace(r.Descrizione) && r.PrezzoUnitario > 0)
            .Select(r => new RigaDocumentoInput(r.Descrizione, r.Quantita, r.PrezzoUnitario, r.AliquotaIva, r.AliquotaIva == 0 ? "N2.2" : null, r.CodiceSpesaTs, r.DispositivoMedicoCe))
            .ToList();

        if (righeValide.Count == 0)
        {
            await OnNotifica.InvokeAsync("⚠️ Inserire almeno una riga con importo maggiore di 0.");
            return;
        }

        var req = new EmettiDocumentoRequest(Cliente.Codcli, TipoDocumento, DataEmissione, MetodoPagamento, PagatoTracciabile, OpposizioneTs, PartitaIvaCliente, CodiceSdiCliente, PecCliente, null, righeValide);
        var creato = await Api.EmettiDocumentoAsync(req);
        if (creato is not null)
        {
            Storico = await Api.GetDocumentiClienteAsync(Cliente.Codcli);
            Righe = [new()];
            await OnNotifica.InvokeAsync($"✅ Documento {creato.Numero}/{creato.Anno} emesso (€ {creato.TotaleDocumento:0.00}).");
        }
    }

    private async Task ScaricaXmlSdi(DocumentoFiscaleDto d)
    {
        var xml = await Api.GetXmlSdiAsync(d.Id);
        if (xml is not null)
        {
            try { await JS.InvokeVoidAsync("otticaDownloadFile", $"FatturaPA_{d.Anno}_{d.Numero:00000}.xml", xml); } catch { }
            await OnNotifica.InvokeAsync($"📥 XML FatturaPA {d.Numero}/{d.Anno} scaricato.");
        }
    }

    private async Task InviaTs(DocumentoFiscaleDto d)
    {
        var esito = await Api.InviaTs730Async(d.Id);
        if (esito is not null)
        {
            Storico = await Api.GetDocumentiClienteAsync(Cliente.Codcli);
            try { await JS.InvokeVoidAsync("otticaDownloadFile", $"TS730_{d.Anno}_{d.Numero:00000}.xml", esito.TracciatoXmlGenerato); } catch { }
            await OnNotifica.InvokeAsync(esito.Messaggio);
        }
    }

    private async Task VerificaEsitoTs(DocumentoFiscaleDto d)
    {
        var esito = await Api.VerificaEsitoTs730Async(d.Id);
        if (esito is not null)
        {
            Storico = await Api.GetDocumentiClienteAsync(Cliente.Codcli);
            await OnNotifica.InvokeAsync(esito.Messaggio);
        }
    }

    private async Task ScaricaRicevutaPdf(DocumentoFiscaleDto d)
    {
        var bytes = await Api.ScaricaRicevutaTsPdfAsync(d.Id);
        if (bytes is not null)
        {
            var b64 = Convert.ToBase64String(bytes);
            try { await JS.InvokeVoidAsync("otticaDownloadBase64Pdf", $"Ricevuta_MEF_{d.Anno}_{d.Numero:00000}.pdf", b64); } catch { }
            await OnNotifica.InvokeAsync("📄 Ricevuta ufficiale PDF scaricata.");
        }
    }

    private Task Chiudi() => OnChiuso.InvokeAsync();
}
