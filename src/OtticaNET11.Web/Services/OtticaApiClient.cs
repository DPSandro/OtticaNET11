using System.Net.Http.Headers;
using System.Net.Http.Json;
using OtticaNET11.Shared.Features.Clienti;
using OtticaNET11.Shared.Features.Lenti;
using OtticaNET11.Shared.Features.Occhiali;
using OtticaNET11.Shared.Features.Privacy;
using OtticaNET11.Shared.Features.Utenti;
using OtticaNET11.Shared.Security;
using OtticaNET11.Shared.Features.Contabilita;

namespace OtticaNET11.Web.Services;

public sealed class OtticaApiClient(HttpClient http, SessionAuthState authState)
{
    private void AttachToken()
    {
        http.DefaultRequestHeaders.Authorization = authState.IsAuthenticated
            ? new AuthenticationHeaderValue("Bearer", authState.AccessToken)
            : null;
    }

    // --- AUTENTICAZIONE ---
    public async Task<bool> LoginAsync(string username, string password)
    {
        var response = await http.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password));
        if (!response.IsSuccessStatusCode)
            return false;

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        if (auth is null)
            return false;

        authState.ImpostaSessione(auth.AccessToken, auth.Username, auth.NomeCompleto, auth.Ruolo);
        return true;
    }

    // --- CLIENTI ---
    public async Task<List<ClienteDto>> CercaClientiAsync(string? query = null)
    {
        AttachToken();
        var url = string.IsNullOrWhiteSpace(query)
            ? "/api/clienti?limit=100"
            : $"/api/clienti?q={Uri.EscapeDataString(query)}&limit=100";
        return await http.GetFromJsonAsync<List<ClienteDto>>(url) ?? [];
    }

    public async Task<ClienteDto?> GetClienteAsync(int codcli)
    {
        AttachToken();
        var res = await http.GetAsync($"/api/clienti/{codcli}");
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<ClienteDto>() : null;
    }

    public async Task<ClienteDto?> CreaClienteAsync(SalvaClienteRequest req)
    {
        AttachToken();
        var res = await http.PostAsJsonAsync("/api/clienti", req);
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<ClienteDto>() : null;
    }

    public async Task<ClienteDto?> AggiornaClienteAsync(int codcli, SalvaClienteRequest req)
    {
        AttachToken();
        var res = await http.PutAsJsonAsync($"/api/clienti/{codcli}", req);
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<ClienteDto>() : null;
    }

    public async Task<bool> EliminaClienteAsync(int codcli)
    {
        AttachToken();
        var res = await http.DeleteAsync($"/api/clienti/{codcli}");
        return res.IsSuccessStatusCode;
    }

    // --- OCCHIALI ---
    public async Task<List<OcchialeDto>> GetOcchialiClienteAsync(int codcli)
    {
        AttachToken();
        return await http.GetFromJsonAsync<List<OcchialeDto>>($"/api/clienti/{codcli}/occhiali") ?? [];
    }

    public async Task<OcchialeDto?> CreaOcchialeAsync(SalvaOcchialeRequest req)
    {
        AttachToken();
        var res = await http.PostAsJsonAsync("/api/occhiali", req);
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<OcchialeDto>() : null;
    }

    public async Task<OcchialeDto?> AggiornaOcchialeAsync(int id, SalvaOcchialeRequest req)
    {
        AttachToken();
        var res = await http.PutAsJsonAsync($"/api/occhiali/{id}", req);
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<OcchialeDto>() : null;
    }

    // --- LENTI A CONTATTO ---
    public async Task<List<LenteContattoDto>> GetLentiClienteAsync(int codcli)
    {
        AttachToken();
        return await http.GetFromJsonAsync<List<LenteContattoDto>>($"/api/clienti/{codcli}/lenti") ?? [];
    }

    public async Task<LenteContattoDto?> CreaLenteAsync(SalvaLenteContattoRequest req)
    {
        AttachToken();
        var res = await http.PostAsJsonAsync("/api/lenti", req);
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<LenteContattoDto>() : null;
    }

    public async Task<LenteContattoDto?> AggiornaLenteAsync(int id, SalvaLenteContattoRequest req)
    {
        AttachToken();
        var res = await http.PutAsJsonAsync($"/api/lenti/{id}", req);
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<LenteContattoDto>() : null;
    }

    // --- PRIVACY SANITARIA (GDPR & MDR) ---
    public async Task<StatoPrivacyClienteDto?> GetStatoPrivacyAsync(int codcli)
    {
        AttachToken();
        var res = await http.GetAsync($"/api/clienti/{codcli}/privacy");
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<StatoPrivacyClienteDto>() : null;
    }

    public async Task<ConsensoPrivacyDto?> RegistraConsensoAsync(int codcli, RegistraConsensoRequest req)
    {
        AttachToken();
        var res = await http.PostAsJsonAsync($"/api/clienti/{codcli}/privacy/consenso", req);
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<ConsensoPrivacyDto>() : null;
    }

    public async Task RegistraStampaInformativaAsync(int codcli)
    {
        AttachToken();
        await http.PostAsync($"/api/clienti/{codcli}/privacy/audit-stampa", null);
    }

    public async Task<string?> EsportaFascicoloJsonAsync(int codcli)
    {
        AttachToken();
        var res = await http.GetAsync($"/api/clienti/{codcli}/privacy/export");
        return res.IsSuccessStatusCode ? await res.Content.ReadAsStringAsync() : null;
    }

    public async Task<EsitoOblioDto?> EseguiOblioAsync(int codcli, string motivo)
    {
        AttachToken();
        var res = await http.PostAsJsonAsync($"/api/clienti/{codcli}/privacy/oblio", new RichiestaOblioRequest(motivo));
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<EsitoOblioDto>() : null;
    }

    // --- GESTIONE OPERATORI ---
    public async Task<List<UtenteDto>> GetUtentiAsync()
    {
        AttachToken();
        return await http.GetFromJsonAsync<List<UtenteDto>>("/api/utenti") ?? [];
    }

    public async Task<(bool Ok, string? Errore)> CreaUtenteAsync(CreaUtenteRequest req)
    {
        AttachToken();
        var res = await http.PostAsJsonAsync("/api/utenti", req);
        return res.IsSuccessStatusCode ? (true, null) : (false, await res.Content.ReadAsStringAsync());
    }

    public async Task<bool> AggiornaUtenteAsync(Guid id, AggiornaUtenteRequest req)
    {
        AttachToken();
        var res = await http.PutAsJsonAsync($"/api/utenti/{id}", req);
        return res.IsSuccessStatusCode;
    }

    public async Task<bool> ResetPasswordUtenteAsync(Guid id, string nuovaPassword)
    {
        AttachToken();
        var res = await http.PatchAsJsonAsync($"/api/utenti/{id}/password", new ResetPasswordRequest(nuovaPassword));
        return res.IsSuccessStatusCode;
    }

    public async Task<bool> CambiaMiaPasswordAsync(string vecchiaPassword, string nuovaPassword)
    {
        AttachToken();
        var res = await http.PostAsJsonAsync("/api/utenti/cambia-mia-password", new CambiaMiaPasswordRequest(vecchiaPassword, nuovaPassword));
        return res.IsSuccessStatusCode;
    }
        // --- CONTABILITA, FATTURAZIONE ELETTRONICA & TESSERA SANITARIA ---
    public async Task<ImpostazioniCentroDto> GetImpostazioniCentroAsync()
    {
        AttachToken();
        return await http.GetFromJsonAsync<ImpostazioniCentroDto>("/api/contabilita/impostazioni") ?? new();
    }

    public async Task<ImpostazioniCentroDto?> SalvaImpostazioniCentroAsync(ImpostazioniCentroDto req)
    {
        AttachToken();
        var res = await http.PutAsJsonAsync("/api/contabilita/impostazioni", req);
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<ImpostazioniCentroDto>() : null;
    }

    public async Task<List<DocumentoFiscaleDto>> GetDocumentiClienteAsync(int codcli)
    {
        AttachToken();
        return await http.GetFromJsonAsync<List<DocumentoFiscaleDto>>($"/api/clienti/{codcli}/documenti") ?? [];
    }

    public async Task<DocumentoFiscaleDto?> EmettiDocumentoAsync(EmettiDocumentoRequest req)
    {
        AttachToken();
        var res = await http.PostAsJsonAsync("/api/contabilita/documenti", req);
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<DocumentoFiscaleDto>() : null;
    }

    public async Task<string?> GetXmlSdiAsync(int docId)
    {
        AttachToken();
        var res = await http.GetAsync($"/api/contabilita/documenti/{docId}/xml-sdi");
        return res.IsSuccessStatusCode ? await res.Content.ReadAsStringAsync() : null;
    }

    public async Task<EsitoInvioTsDto?> InviaTs730Async(int docId)
    {
        AttachToken();
        var res = await http.PostAsync($"/api/contabilita/documenti/{docId}/invia-ts", null);
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<EsitoInvioTsDto>() : null;
    }
     public async Task<EsitoInvioTsDto?> VerificaEsitoTs730Async(int docId)
    {
        AttachToken();
        var res = await http.PostAsync($"/api/contabilita/documenti/{docId}/verifica-esito-ts", null);
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<EsitoInvioTsDto>() : null;
    }

    public async Task<byte[]?> ScaricaRicevutaTsPdfAsync(int docId)
    {
        AttachToken();
        var res = await http.GetAsync($"/api/contabilita/documenti/{docId}/ricevuta-ts-pdf");
        return res.IsSuccessStatusCode ? await res.Content.ReadAsByteArrayAsync() : null;
    }
        public async Task<List<VoceCodaTsDto>> GetCodaTs730Async()
    {
        AttachToken();
        return await http.GetFromJsonAsync<List<VoceCodaTsDto>>("/api/contabilita/coda-ts") ?? [];
    }

    public async Task<EsitoInvioTsDto?> InviaLottoTs730Async(List<int> documentoIds)
    {
        AttachToken();
        var res = await http.PostAsJsonAsync("/api/contabilita/invia-lotto-ts", new InvioLottoTsRequest(documentoIds));
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<EsitoInvioTsDto>() : null;
    }


}
