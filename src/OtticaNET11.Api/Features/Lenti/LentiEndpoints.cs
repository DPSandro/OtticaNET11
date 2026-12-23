using Dapper;
using Npgsql;
using OtticaNET11.Api.Common.Endpoints;
using OtticaNET11.Shared.Features.Lenti;
using OtticaNET11.Shared.Security;

namespace OtticaNET11.Api.Features.Lenti;

public sealed class LentiEndpoints : IEndpoint
{
    private const string SelectColumns = """
        id, lnnsk, codcli, lndatask, creato_il, aggiornato_il,
        lnrlodsph, lnrlossph, lnrlodcyl, lnrloscyl, lnrlodax, lnrlosax,
        lnkrodd1, lnkrodd2, lnkrosd1, lnkrosd2, lnkrodax, lnkrosax, lnkrodsh, lnkrossh,
        lacoddt, lacosdt, lacodmrc, lacosmrc, lacodtp, lacostp, lacodrb, lacosrb,
        lacodsph, lacossph, lacodcyl, lacoscyl, lacodax, lacosax,
        lacoddia, lacosdia, lacodvs, lacosvs, lacdxnote, lacsxnote
        """;

    private const string SplitOn = "lnrlodsph,lnkrodd1,lacoddt";

    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/clienti/{codcli:int}/lenti", async (int codcli, NpgsqlDataSource dataSource, CancellationToken ct) =>
        {
            await using var conn = await dataSource.OpenConnectionAsync(ct);
            var schede = await conn.QueryAsync<LenteContattoDto, RefrazioneLentiDto, CheratometriaDto, ParametriLacDto, LenteContattoDto>(
                $"SELECT {SelectColumns} FROM lenti WHERE codcli = @Codcli ORDER BY lndatask DESC, id DESC;",
                MapDto,
                new { Codcli = codcli },
                splitOn: SplitOn);
            return Results.Ok(schede);
        })
        .WithTags("Contattologia (Lenti)")
        .RequireAuthorization(PolicyNames.VenditaBase);

        var group = app.MapGroup("/api/lenti")
            .WithTags("Contattologia (Lenti)")
            .RequireAuthorization(PolicyNames.VenditaBase);

        group.MapGet("/{id:int}", async (int id, NpgsqlDataSource dataSource, CancellationToken ct) =>
        {
            await using var conn = await dataSource.OpenConnectionAsync(ct);
            var schede = await conn.QueryAsync<LenteContattoDto, RefrazioneLentiDto, CheratometriaDto, ParametriLacDto, LenteContattoDto>(
                $"SELECT {SelectColumns} FROM lenti WHERE id = @Id;",
                MapDto,
                new { Id = id },
                splitOn: SplitOn);
            var scheda = schede.SingleOrDefault();
            return scheda is null ? Results.NotFound() : Results.Ok(scheda);
        });

        group.MapPost("/", async (SalvaLenteContattoRequest req, NpgsqlDataSource dataSource, CancellationToken ct) =>
        {
            if (req.Codcli <= 0)
                return Results.BadRequest(new { Message = "Codice cliente non valido." });

            await using var conn = await dataSource.OpenConnectionAsync(ct);
            var clienteEsiste = await conn.ExecuteScalarAsync<bool>(
                "SELECT EXISTS(SELECT 1 FROM clienti WHERE codcli = @Codcli);", new { req.Codcli });

            if (!clienteEsiste)
                return Results.BadRequest(new { Message = $"Il cliente {req.Codcli} non esiste." });

            await conn.ExecuteAsync(
                "SELECT setval(pg_get_serial_sequence('lenti', 'id'), COALESCE((SELECT MAX(id) FROM lenti), 0) + 1, false);");

            var progressivo = req.Lnnsk > 0
                ? req.Lnnsk
                : await conn.ExecuteScalarAsync<int>(
                    "SELECT COALESCE(MAX(lnnsk), 0) + 1 FROM lenti WHERE codcli = @Codcli;", new { req.Codcli });

            var righe = await conn.QueryAsync<LenteContattoDto, RefrazioneLentiDto, CheratometriaDto, ParametriLacDto, LenteContattoDto>(
                $"""
                INSERT INTO lenti (
                    lnnsk, codcli, lndatask, lacoddt, lacosdt,
                    lnrlodsph, lnrlossph, lnrlodcyl, lnrloscyl, lnrlodax, lnrlosax,
                    lnkrodd1, lnkrodd2, lnkrosd1, lnkrosd2, lnkrodax, lnkrosax, lnkrodsh, lnkrossh,
                    lacodmrc, lacosmrc, lacodtp, lacostp, lacodrb, lacosrb,
                    lacodsph, lacossph, lacodcyl, lacoscyl, lacodax, lacosax,
                    lacoddia, lacosdia, lacodvs, lacosvs, lacdxnote, lacsxnote
                )
                VALUES (
                    @Lnnsk, @Codcli, @Lndatask, @Lacoddt, @Lacosdt,
                    @Lnrlodsph, @Lnrlossph, @Lnrlodcyl, @Lnrloscyl, @Lnrlodax, @Lnrlosax,
                    @Lnkrodd1, @Lnkrodd2, @Lnkrosd1, @Lnkrosd2, @Lnkrodax, @Lnkrosax, @Lnkrodsh, @Lnkrossh,
                    @Lacodmrc, @Lacosmrc, @Lacodtp, @Lacostp, @Lacodrb, @Lacosrb,
                    @Lacodsph, @Lacossph, @Lacodcyl, @Lacoscyl, @Lacodax, @Lacosax,
                    @Lacoddia, @Lacosdia, @Lacodvs, @Lacosvs, @Lacdxnote, @Lacsxnote
                )
                RETURNING {SelectColumns};
                """,
                MapDto,
                BuildParameters(0, progressivo, req),
                splitOn: SplitOn);

            var creata = righe.Single();
            return Results.Created($"/api/lenti/{creata.Id}", creata);
        })
        .RequireAuthorization(PolicyNames.AreaClinica);

        group.MapPut("/{id:int}", async (int id, SalvaLenteContattoRequest req, NpgsqlDataSource dataSource, CancellationToken ct) =>
        {
            await using var conn = await dataSource.OpenConnectionAsync(ct);
            var righe = await conn.QueryAsync<LenteContattoDto, RefrazioneLentiDto, CheratometriaDto, ParametriLacDto, LenteContattoDto>(
                $"""
                UPDATE lenti
                SET lnnsk = @Lnnsk, lndatask = @Lndatask, lacoddt = @Lacoddt, lacosdt = @Lacosdt,
                    lnrlodsph = @Lnrlodsph, lnrlossph = @Lnrlossph, lnrlodcyl = @Lnrlodcyl, lnrloscyl = @Lnrloscyl, lnrlodax = @Lnrlodax, lnrlosax = @Lnrlosax,
                    lnkrodd1 = @Lnkrodd1, lnkrodd2 = @Lnkrodd2, lnkrosd1 = @Lnkrosd1, lnkrosd2 = @Lnkrosd2, lnkrodax = @Lnkrodax, lnkrosax = @Lnkrosax, lnkrodsh = @Lnkrodsh, lnkrossh = @Lnkrossh,
                    lacodmrc = @Lacodmrc, lacosmrc = @Lacosmrc, lacodtp = @Lacodtp, lacostp = @Lacostp, lacodrb = @Lacodrb, lacosrb = @Lacosrb,
                    lacodsph = @Lacodsph, lacossph = @Lacossph, lacodcyl = @Lacodcyl, lacoscyl = @Lacoscyl, lacodax = @Lacodax, lacosax = @Lacosax,
                    lacoddia = @Lacoddia, lacosdia = @Lacosdia, lacodvs = @Lacodvs, lacosvs = @Lacosvs, lacdxnote = @Lacdxnote, lacsxnote = @Lacsxnote,
                    aggiornato_il = NOW()
                WHERE id = @Id
                RETURNING {SelectColumns};
                """,
                MapDto,
                BuildParameters(id, req.Lnnsk, req),
                splitOn: SplitOn);

            var aggiornata = righe.SingleOrDefault();
            return aggiornata is null ? Results.NotFound() : Results.Ok(aggiornata);
        })
        .RequireAuthorization(PolicyNames.AreaClinica);

        group.MapDelete("/{id:int}", async (int id, NpgsqlDataSource dataSource, CancellationToken ct) =>
        {
            await using var conn = await dataSource.OpenConnectionAsync(ct);
            var righe = await conn.ExecuteAsync("DELETE FROM lenti WHERE id = @Id;", new { Id = id });
            return righe == 0 ? Results.NotFound() : Results.NoContent();
        })
        .RequireAuthorization(PolicyNames.SoloTitolare);
    }

    private static LenteContattoDto MapDto(
        LenteContattoDto baseDto,
        RefrazioneLentiDto? refrazione,
        CheratometriaDto? chera,
        ParametriLacDto? lac) =>
        baseDto with
        {
            Refrazione = refrazione ?? new(),
            Cheratometria = chera ?? new(),
            Lac = lac ?? new()
        };

    private static DateTime ToUnspecified(DateTime dt) =>
        DateTime.SpecifyKind(dt == default ? DateTime.Now : dt, DateTimeKind.Unspecified);

    private static DateTime? ToUnspecifiedNullable(DateTime? dt) =>
        dt.HasValue ? DateTime.SpecifyKind(dt.Value, DateTimeKind.Unspecified) : null;

    private static object BuildParameters(int id, int progressivo, SalvaLenteContattoRequest req)
    {
        var r = req.Refrazione;
        var k = req.Cheratometria;
        var l = req.Lac;
        return new
        {
            Id = id,
            Lnnsk = progressivo,
            req.Codcli,
            Lndatask = ToUnspecified(req.Lndatask),
            Lacoddt = ToUnspecifiedNullable(l.Lacoddt),
            Lacosdt = ToUnspecifiedNullable(l.Lacosdt),
            r.Lnrlodsph,
            r.Lnrlossph,
            r.Lnrlodcyl,
            r.Lnrloscyl,
            r.Lnrlodax,
            r.Lnrlosax,
            k.Lnkrodd1,
            k.Lnkrodd2,
            k.Lnkrosd1,
            k.Lnkrosd2,
            k.Lnkrodax,
            k.Lnkrosax,
            k.Lnkrodsh,
            k.Lnkrossh,
            l.Lacodmrc,
            l.Lacosmrc,
            l.Lacodtp,
            l.Lacostp,
            l.Lacodrb,
            l.Lacosrb,
            l.Lacodsph,
            l.Lacossph,
            l.Lacodcyl,
            l.Lacoscyl,
            l.Lacodax,
            l.Lacosax,
            l.Lacoddia,
            l.Lacosdia,
            l.Lacodvs,
            l.Lacosvs,
            l.Lacdxnote,
            l.Lacsxnote
        };
    }
}
