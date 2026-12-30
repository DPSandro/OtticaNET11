using System.Security.Claims;
using Npgsql;
using OtticaNET11.Api.Common.Endpoints;
using OtticaNET11.Shared.Features.Privacy;
using OtticaNET11.Shared.Security;

namespace OtticaNET11.Api.Features.Privacy;

public sealed class PrivacyEndpoints : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/clienti/{codcli:int}/privacy")
            .WithTags("Privacy Sanitaria (GDPR & MDR)")
            .RequireAuthorization(PolicyNames.VenditaBase);

        group.MapGet("/", async (int codcli, NpgsqlDataSource ds, CancellationToken ct) =>
        {
            var stato = await PrivacyService.GetStatoAsync(ds, codcli, ct);
            return stato is null ? Results.NotFound() : Results.Ok(stato);
        });

        group.MapPost("/consenso", async (int codcli, RegistraConsensoRequest req, ClaimsPrincipal user, NpgsqlDataSource ds, CancellationToken ct) =>
        {
            var op = user.Identity?.Name ?? "sconosciuto";
            var res = await PrivacyService.RegistraConsensoAsync(ds, codcli, op, req, ct);
            return res is null ? Results.NotFound() : Results.Ok(res);
        });

        group.MapPost("/audit-stampa", async (int codcli, ClaimsPrincipal user, NpgsqlDataSource ds, CancellationToken ct) =>
        {
            var op = user.Identity?.Name ?? "sconosciuto";
            await PrivacyService.RegistraAuditStampaAsync(ds, codcli, op, ct);
            return Results.Ok();
        });

        group.MapGet("/export", async (int codcli, ClaimsPrincipal user, NpgsqlDataSource ds, CancellationToken ct) =>
        {
            var op = user.Identity?.Name ?? "sconosciuto";
            var json = await PrivacyService.EsportaFascicoloJsonAsync(ds, codcli, op, ct);
            return json is null ? Results.NotFound() : Results.Text(json, "application/json");
        });

        group.MapPost("/oblio", async (int codcli, RichiestaOblioRequest req, ClaimsPrincipal user, NpgsqlDataSource ds, CancellationToken ct) =>
        {
            var op = user.Identity?.Name ?? "sconosciuto";
            var esito = await PrivacyService.EseguiOblioAsync(ds, codcli, op, req, ct);
            return Results.Ok(esito);
        })
        .RequireAuthorization(PolicyNames.SoloTitolare);
    }
}
