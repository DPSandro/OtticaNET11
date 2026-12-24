using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Aspire.Hosting;
using Aspire.Hosting.Testing;
using Dapper;
using Npgsql;
using OtticaNET11.Shared.Features.Clienti;
using OtticaNET11.Shared.Features.Lenti;
using OtticaNET11.Shared.Features.Occhiali;
using OtticaNET11.Shared.Features.Utenti;
using OtticaNET11.Shared.Security;

namespace OtticaNET11.Tests;

public sealed class GestionaleIntegrationTests : IAsyncLifetime
{
    private DistributedApplication _app = null!;
    private HttpClient _client = null!;
    private DumpTestSeed _seed = null!;
    private string _pgConnString = string.Empty;
    private string? _previousEnv;

    public async Task InitializeAsync()
    {
        _previousEnv = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");
        Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", "Testing");

        _seed = LegacyDumpLoader.LoadSeed();

        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.OtticaNET11_AppHost>();

        _app = await appHost.BuildAsync();
        await _app.StartAsync();

        _pgConnString = await _app.GetConnectionStringAsync("otticanetdb")
            ?? throw new InvalidOperationException("Connection string 'otticanetdb' non trovata.");

        await LegacyDumpLoader.ImportSeedAsync(_pgConnString, _seed);

        _client = _app.CreateHttpClient("otticanet11-api");
        await AutenticaComeAsync("admin", "Admin123!");
    }

    public async Task DisposeAsync()
    {
        if (!string.IsNullOrWhiteSpace(_pgConnString))
        {
            await using var conn = new NpgsqlConnection(_pgConnString);
            await conn.OpenAsync();
            await conn.ExecuteAsync("""
                DELETE FROM utenti WHERE username <> 'admin';
                TRUNCATE TABLE lenti, occhiali, clienti RESTART IDENTITY CASCADE;
                """);
        }

        _client.Dispose();
        await _app.DisposeAsync();
        Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", _previousEnv);
    }

    private async Task AutenticaComeAsync(string username, string password)
    {
        var res = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password));
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
    }

    [Fact]
    public async Task ClienteImportatoDaDump_VieneLettoConTuttiICampiReali()
    {
        var cliente = await _client.GetFromJsonAsync<ClienteDto>($"/api/clienti/{_seed.CodcliAtteso}");

        Assert.NotNull(cliente);
        Assert.Equal(_seed.CodcliAtteso, cliente.Codcli);
        Assert.False(string.IsNullOrWhiteSpace(cliente.Cognome));
        Assert.True(cliente.FlagPrivacy);
    }

    [Fact]
    public async Task StoricoOcchialiELenti_VengonoMappatiCorrettamenteDaiDatiDump()
    {
        var occhiali = await _client.GetFromJsonAsync<List<OcchialeDto>>($"/api/clienti/{_seed.CodcliAtteso}/occhiali");
        Assert.NotNull(occhiali);
        Assert.NotEmpty(occhiali);
        Assert.Equal(_seed.CodcliAtteso, occhiali[0].Codcli);

        var lenti = await _client.GetFromJsonAsync<List<LenteContattoDto>>($"/api/clienti/{_seed.CodcliAtteso}/lenti");
        Assert.NotNull(lenti);
        Assert.NotEmpty(lenti);
        Assert.NotNull(lenti[0].Refrazione);
        Assert.NotNull(lenti[0].Cheratometria);
        Assert.NotNull(lenti[0].Lac);
    }

    [Fact]
    public async Task Commesso_PuoGestireClienti_MaNonPuoCreareSchedeCliniche()
    {
        var createRes = await _client.PostAsJsonAsync("/api/utenti",
            new CreaUtenteRequest("commesso.test", "Password123!", "Commesso Prova", Ruoli.Commesso));
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);

        await AutenticaComeAsync("commesso.test", "Password123!");

        var getClienteRes = await _client.GetAsync($"/api/clienti/{_seed.CodcliAtteso}");
        Assert.Equal(HttpStatusCode.OK, getClienteRes.StatusCode);

        var postOcchialeRes = await _client.PostAsJsonAsync("/api/occhiali", new SalvaOcchialeRequest
        {
            Codcli = _seed.CodcliAtteso,
            Ocdatask = DateTime.Now,
            Ocrlodsph = "-1.00"
        });
        Assert.Equal(HttpStatusCode.Forbidden, postOcchialeRes.StatusCode);
    }
}
