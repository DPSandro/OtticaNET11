using Dapper;
using Npgsql;
using OtticaNET11.Api.Common.Endpoints;
using OtticaNET11.Shared.Features.Occhiali;
using OtticaNET11.Shared.Security;

namespace OtticaNET11.Api.Features.Occhiali;

public sealed class OcchialiEndpoints : IEndpoint
{
    private const string SelectColumns = """
        id, codcli, ocnsk, ocdatask,
        ocrlodsph, ocrlossph, ocrlodcyl, ocrloscyl, ocrlodax, ocrlosax,
        ocrlodadd, ocrlosadd, ocrloddp, ocrlosdp, ocrlodvs, ocrlosvs, ocrldom,
        ocrvodsph, ocrvossph, ocrvodcyl, ocrvoscyl, ocrvodax, ocrvosax,
        ocrvodadd, ocrvosadd, ocrvoddp, ocrvosdp, ocrvodvs, ocrvosvs,
        ocrlmntmrc, ocrlmntmod, ocrlmntcol, ocrlmntcal,
        ocrllenmrc, ocrllenmod, ocrllencol, ocrllendia, ocrllentrat, ocrllenh, ocrllenlav,
        ocrvmntmrc, ocrvmntmod, ocrvmntcol, ocrvmntcal,
        ocrvlenmrc, ocrvlenmod, ocrvlencol, ocrvlendia, ocrvlentrat, ocrvlenh, ocrvlenlav,
        oclnote, ocvnote, creato_il, aggiornato_il
        """;

    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/clienti/{codcli:int}/occhiali", async (int codcli, NpgsqlDataSource dataSource, CancellationToken ct) =>
        {
            await using var conn = await dataSource.OpenConnectionAsync(ct);
            var schede = await conn.QueryAsync<OcchialeDto>(
                $"SELECT {SelectColumns} FROM occhiali WHERE codcli = @Codcli ORDER BY ocdatask DESC, id DESC;",
                new { Codcli = codcli });
            return Results.Ok(schede);
        })
        .WithTags("Schede Occhiali")
        .RequireAuthorization(PolicyNames.VenditaBase);

        var group = app.MapGroup("/api/occhiali")
            .WithTags("Schede Occhiali")
            .RequireAuthorization(PolicyNames.VenditaBase);

        group.MapGet("/{id:int}", async (int id, NpgsqlDataSource dataSource, CancellationToken ct) =>
        {
            await using var conn = await dataSource.OpenConnectionAsync(ct);
            var scheda = await conn.QuerySingleOrDefaultAsync<OcchialeDto>(
                $"SELECT {SelectColumns} FROM occhiali WHERE id = @Id;",
                new { Id = id });
            return scheda is null ? Results.NotFound() : Results.Ok(scheda);
        });

        group.MapPost("/", async (SalvaOcchialeRequest req, NpgsqlDataSource dataSource, CancellationToken ct) =>
        {
            if (req.Codcli <= 0)
                return Results.BadRequest(new { Message = "Codice cliente non valido." });

            await using var conn = await dataSource.OpenConnectionAsync(ct);

            var clienteEsiste = await conn.ExecuteScalarAsync<bool>(
                "SELECT EXISTS(SELECT 1 FROM clienti WHERE codcli = @Codcli);",
                new { req.Codcli });

            if (!clienteEsiste)
                return Results.BadRequest(new { Message = $"Il cliente {req.Codcli} non esiste." });

            await conn.ExecuteAsync(
                "SELECT setval(pg_get_serial_sequence('occhiali', 'id'), COALESCE((SELECT MAX(id) FROM occhiali), 0) + 1, false);");

            var progressivo = req.Ocnsk > 0
                ? req.Ocnsk
                : await conn.ExecuteScalarAsync<int>(
                    "SELECT COALESCE(MAX(ocnsk), 0) + 1 FROM occhiali WHERE codcli = @Codcli;",
                    new { req.Codcli });

            var parametri = BuildParameters(0, progressivo, req);

            var creata = await conn.QuerySingleAsync<OcchialeDto>(
                $"""
                INSERT INTO occhiali (
                    codcli, ocnsk, ocdatask,
                    ocrlodsph, ocrlossph, ocrlodcyl, ocrloscyl, ocrlodax, ocrlosax,
                    ocrlodadd, ocrlosadd, ocrloddp, ocrlosdp, ocrlodvs, ocrlosvs, ocrldom,
                    ocrvodsph, ocrvossph, ocrvodcyl, ocrvoscyl, ocrvodax, ocrvosax,
                    ocrvodadd, ocrvosadd, ocrvoddp, ocrvosdp, ocrvodvs, ocrvosvs,
                    ocrlmntmrc, ocrlmntmod, ocrlmntcol, ocrlmntcal,
                    ocrllenmrc, ocrllenmod, ocrllencol, ocrllendia, ocrllentrat, ocrllenh, ocrllenlav,
                    ocrvmntmrc, ocrvmntmod, ocrvmntcol, ocrvmntcal,
                    ocrvlenmrc, ocrvlenmod, ocrvlencol, ocrvlendia, ocrvlentrat, ocrvlenh, ocrvlenlav,
                    oclnote, ocvnote
                )
                VALUES (
                    @Codcli, @Ocnsk, @Ocdatask,
                    @Ocrlodsph, @Ocrlossph, @Ocrlodcyl, @Ocrloscyl, @Ocrlodax, @Ocrlosax,
                    @Ocrlodadd, @Ocrlosadd, @Ocrloddp, @Ocrlosdp, @Ocrlodvs, @Ocrlosvs, @Ocrldom,
                    @Ocrvodsph, @Ocrvossph, @Ocrvodcyl, @Ocrvoscyl, @Ocrvodax, @Ocrvosax,
                    @Ocrvodadd, @Ocrvosadd, @Ocrvoddp, @Ocrvosdp, @Ocrvodvs, @Ocrvosvs,
                    @Ocrlmntmrc, @Ocrlmntmod, @Ocrlmntcol, @Ocrlmntcal,
                    @Ocrllenmrc, @Ocrllenmod, @Ocrllencol, @Ocrllendia, @Ocrllentrat, @Ocrllenh, @Ocrllenlav,
                    @Ocrvmntmrc, @Ocrvmntmod, @Ocrvmntcol, @Ocrvmntcal,
                    @Ocrvlenmrc, @Ocrvlenmod, @Ocrvlencol, @Ocrvlendia, @Ocrvlentrat, @Ocrvlenh, @Ocrvlenlav,
                    @Oclnote, @Ocvnote
                )
                RETURNING {SelectColumns};
                """,
                parametri);

            return Results.Created($"/api/occhiali/{creata.Id}", creata);
        })
        .RequireAuthorization(PolicyNames.AreaClinica);

        group.MapPut("/{id:int}", async (int id, SalvaOcchialeRequest req, NpgsqlDataSource dataSource, CancellationToken ct) =>
        {
            await using var conn = await dataSource.OpenConnectionAsync(ct);

            var parametri = BuildParameters(id, req.Ocnsk, req);

            var aggiornata = await conn.QuerySingleOrDefaultAsync<OcchialeDto>(
                $"""
                UPDATE occhiali
                SET ocnsk = @Ocnsk,
                    ocdatask = @Ocdatask,
                    ocrlodsph = @Ocrlodsph, ocrlossph = @Ocrlossph, ocrlodcyl = @Ocrlodcyl, ocrloscyl = @Ocrloscyl, ocrlodax = @Ocrlodax, ocrlosax = @Ocrlosax,
                    ocrlodadd = @Ocrlodadd, ocrlosadd = @Ocrlosadd, ocrloddp = @Ocrloddp, ocrlosdp = @Ocrlosdp, ocrlodvs = @Ocrlodvs, ocrlosvs = @Ocrlosvs, ocrldom = @Ocrldom,
                    ocrvodsph = @Ocrvodsph, ocrvossph = @Ocrvossph, ocrvodcyl = @Ocrvodcyl, ocrvoscyl = @Ocrvoscyl, ocrvodax = @Ocrvodax, ocrvosax = @Ocrvosax,
                    ocrvodadd = @Ocrvodadd, ocrvosadd = @Ocrvosadd, ocrvoddp = @Ocrvoddp, ocrvosdp = @Ocrvosdp, ocrvodvs = @Ocrvodvs, ocrvosvs = @Ocrvosvs,
                    ocrlmntmrc = @Ocrlmntmrc, ocrlmntmod = @Ocrlmntmod, ocrlmntcol = @Ocrlmntcol, ocrlmntcal = @Ocrlmntcal,
                    ocrllenmrc = @Ocrllenmrc, ocrllenmod = @Ocrllenmod, ocrllencol = @Ocrllencol, ocrllendia = @Ocrllendia, ocrllentrat = @Ocrllentrat, ocrllenh = @Ocrllenh, ocrllenlav = @Ocrllenlav,
                    ocrvmntmrc = @Ocrvmntmrc, ocrvmntmod = @Ocrvmntmod, ocrvmntcol = @Ocrvmntcol, ocrvmntcal = @Ocrvmntcal,
                    ocrvlenmrc = @Ocrvlenmrc, ocrvlenmod = @Ocrvlenmod, ocrvlencol = @Ocrvlencol, ocrvlendia = @Ocrvlendia, ocrvlentrat = @Ocrvlentrat, ocrvlenh = @Ocrvlenh, ocrvlenlav = @Ocrvlenlav,
                    oclnote = @Oclnote, ocvnote = @Ocvnote,
                    aggiornato_il = NOW()
                WHERE id = @Id
                RETURNING {SelectColumns};
                """,
                parametri);

            return aggiornata is null ? Results.NotFound() : Results.Ok(aggiornata);
        })
        .RequireAuthorization(PolicyNames.AreaClinica);

        group.MapDelete("/{id:int}", async (int id, NpgsqlDataSource dataSource, CancellationToken ct) =>
        {
            await using var conn = await dataSource.OpenConnectionAsync(ct);
            var righe = await conn.ExecuteAsync("DELETE FROM occhiali WHERE id = @Id;", new { Id = id });
            return righe == 0 ? Results.NotFound() : Results.NoContent();
        })
        .RequireAuthorization(PolicyNames.SoloTitolare);
    }

    private static object BuildParameters(int id, int progressivo, SalvaOcchialeRequest req)
    {
        var dataScheda = req.Ocdatask == default
            ? DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified)
            : DateTime.SpecifyKind((DateTime)req.Ocdatask, DateTimeKind.Unspecified);

        return new
        {
            Id = id,
            req.Codcli,
            Ocnsk = progressivo,
            Ocdatask = dataScheda,
            req.Ocrlodsph,
            req.Ocrlossph,
            req.Ocrlodcyl,
            req.Ocrloscyl,
            req.Ocrlodax,
            req.Ocrlosax,
            req.Ocrlodadd,
            req.Ocrlosadd,
            req.Ocrloddp,
            req.Ocrlosdp,
            req.Ocrlodvs,
            req.Ocrlosvs,
            req.Ocrldom,
            req.Ocrvodsph,
            req.Ocrvossph,
            req.Ocrvodcyl,
            req.Ocrvoscyl,
            req.Ocrvodax,
            req.Ocrvosax,
            req.Ocrvodadd,
            req.Ocrvosadd,
            req.Ocrvoddp,
            req.Ocrvosdp,
            req.Ocrvodvs,
            req.Ocrvosvs,
            req.Ocrlmntmrc,
            req.Ocrlmntmod,
            req.Ocrlmntcol,
            req.Ocrlmntcal,
            req.Ocrllenmrc,
            req.Ocrllenmod,
            req.Ocrllencol,
            req.Ocrllendia,
            req.Ocrllentrat,
            req.Ocrllenh,
            req.Ocrllenlav,
            req.Ocrvmntmrc,
            req.Ocrvmntmod,
            req.Ocrvmntcol,
            req.Ocrvmntcal,
            req.Ocrvlenmrc,
            req.Ocrvlenmod,
            req.Ocrvlencol,
            req.Ocrvlendia,
            req.Ocrvlentrat,
            req.Ocrvlenh,
            req.Ocrvlenlav,
            req.Oclnote,
            req.Ocvnote
        };
    }
}
