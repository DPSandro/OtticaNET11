using System.Security.Claims;
using Npgsql;
using OtticaNET11.Api.Common.Endpoints;
using OtticaNET11.Shared.Features.Contabilita;
using OtticaNET11.Shared.Security;

namespace OtticaNET11.Api.Features.Contabilita;

public sealed class ContabilitaEndpoints : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/contabilita")
            .WithTags("Fatturazione Elettronica & Tessera Sanitaria")
            .RequireAuthorization(PolicyNames.VenditaBase);

        group.MapGet("/impostazioni", async (NpgsqlDataSource ds, CancellationToken ct) =>
            Results.Ok(await ContabilitaService.GetImpostazioniAsync(ds, ct)));

        group.MapPut("/impostazioni", async (ImpostazioniCentroDto req, NpgsqlDataSource ds, CancellationToken ct) =>
            Results.Ok(await ContabilitaService.SalvaImpostazioniAsync(ds, req, ct)))
            .RequireAuthorization(PolicyNames.SoloTitolare);

        app.MapGet("/api/clienti/{codcli:int}/documenti", async (int codcli, NpgsqlDataSource ds, CancellationToken ct) =>
            Results.Ok(await ContabilitaService.GetDocumentiClienteAsync(ds, codcli, ct)))
            .WithTags("Fatturazione Elettronica & Tessera Sanitaria")
            .RequireAuthorization(PolicyNames.VenditaBase);

        group.MapPost("/documenti", async (EmettiDocumentoRequest req, ClaimsPrincipal user, NpgsqlDataSource ds, CancellationToken ct) =>
        {
            if (req.Righe.Count == 0)
                return Results.BadRequest(new { Message = "Inserire almeno una riga nel documento." });

            var op = user.Identity?.Name ?? "operatore";
            var creato = await ContabilitaService.EmettiDocumentoAsync(ds, op, req, ct);
            return creato is null ? Results.NotFound() : Results.Created($"/api/contabilita/documenti/{creato.Id}", creato);
        });

        group.MapGet("/documenti/{id:int}/xml-sdi", async (int id, NpgsqlDataSource ds, CancellationToken ct) =>
        {
            var xml = await ContabilitaService.GetXmlSdiAsync(ds, id, ct);
            return xml is null ? Results.NotFound() : Results.Text(xml, "application/xml");
        });

        group.MapGet("/coda-ts", async (NpgsqlDataSource ds, CancellationToken ct) =>
            Results.Ok(await TesseraSanitariaWorkflowService.GetCodaTsAsync(ds, ct)))
            .RequireAuthorization(PolicyNames.SoloTitolare);

        group.MapPost("/invia-lotto-ts", async (InvioLottoTsRequest req, IHttpClientFactory httpFactory, NpgsqlDataSource ds, CancellationToken ct) =>
        {
            if (req.DocumentoIds.Count == 0)
                return Results.BadRequest(new { Message = "Selezionare almeno un documento." });

            using var http = httpFactory.CreateClient("MEF_STS");
            var esito = await TesseraSanitariaWorkflowService.TrasmettiLottoAsync(ds, http, req.DocumentoIds, ct);
            return esito is null ? Results.NotFound() : Results.Ok(esito);
        })
        .RequireAuthorization(PolicyNames.SoloTitolare);

        group.MapPost("/documenti/{id:int}/invia-ts", async (int id, IHttpClientFactory httpFactory, NpgsqlDataSource ds, CancellationToken ct) =>
        {
            using var http = httpFactory.CreateClient("MEF_STS");
            var esito = await TesseraSanitariaWorkflowService.TrasmettiTelematicoAsync(ds, http, id, ct);
            return esito is null ? Results.NotFound() : Results.Ok(esito);
        });

        group.MapPost("/documenti/{id:int}/verifica-esito-ts", async (int id, IHttpClientFactory httpFactory, NpgsqlDataSource ds, CancellationToken ct) =>
        {
            using var http = httpFactory.CreateClient("MEF_STS");
            var esito = await TesseraSanitariaWorkflowService.VerificaEsitoERicevutaAsync(ds, http, id, ct);
            return esito is null ? Results.NotFound() : Results.Ok(esito);
        });

        group.MapGet("/documenti/{id:int}/ricevuta-ts-pdf", async (int id, NpgsqlDataSource ds, CancellationToken ct) =>
        {
            var pdfBytes = await TesseraSanitariaWorkflowService.GetRicevutaPdfAsync(ds, id, ct);
            return pdfBytes is null ? Results.NotFound() : Results.File(pdfBytes, "application/pdf", $"Ricevuta_STS_{id}.pdf");
        });
    }
}
