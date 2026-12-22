using Dapper;
using Npgsql;
using OtticaNET11.Api.Common.Endpoints;
using OtticaNET11.Shared.Features.Clienti;
using OtticaNET11.Shared.Security;

namespace OtticaNET11.Api.Features.Clienti;

public sealed class ClientiEndpoints : IEndpoint
{
    private const string SelectColumns = """
        codcli, dataskcli, nome, cognome, datanasc, codfis, sesso,
        indirizzo, citta, prov, cap, tel, cel, flag_privacy,creato_il,aggiornato_il
        """;

    public static void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/clienti")
            .WithTags("Anagrafica Clienti")
            .RequireAuthorization(PolicyNames.VenditaBase);

        // 1. RICERCA RAPIDA / ELENCO CLIENTI
        group.MapGet("/", async (string? q, NpgsqlDataSource dataSource, CancellationToken ct) =>
        {
            await using var conn = await dataSource.OpenConnectionAsync(ct);

            if (string.IsNullOrWhiteSpace(q))
            {
                var recenti = await conn.QueryAsync<ClienteDto>(
                    $"""
                    SELECT {SelectColumns}
                    FROM clienti
                    ORDER BY cognome ASC, nome ASC
                    LIMIT 50;
                    """);
                return Results.Ok(recenti);
            }

            var filtro = $"%{q.Trim()}%";
            var risultati = await conn.QueryAsync<ClienteDto>(
                $"""
                SELECT {SelectColumns}
                FROM clienti
                WHERE cognome ILIKE @Filtro
                   OR nome ILIKE @Filtro
                   OR (cognome || ' ' || nome) ILIKE @Filtro
                   OR (nome || ' ' || cognome) ILIKE @Filtro
                   OR codfis ILIKE @Filtro
                   OR tel ILIKE @Filtro
                   OR cel ILIKE @Filtro
                ORDER BY cognome ASC, nome ASC
                LIMIT 50;
                """,
                new { Filtro = filtro });

            return Results.Ok(risultati);
        });

        // 2. DETTAGLIO CLIENTE PER CODCLI
        group.MapGet("/{codcli:int}", async (int codcli, NpgsqlDataSource dataSource, CancellationToken ct) =>
        {
            await using var conn = await dataSource.OpenConnectionAsync(ct);

            var cliente = await conn.QuerySingleOrDefaultAsync<ClienteDto>(
                $"""
                SELECT {SelectColumns}
                FROM clienti
                WHERE codcli = @Codcli;
                """,
                new { Codcli = codcli });

            return cliente is null
                ? Results.NotFound(new { Message = $"Cliente {codcli} non trovato." })
                : Results.Ok(cliente);
        });

        // 3. NUOVO CLIENTE
        group.MapPost("/", async (SalvaClienteRequest request, NpgsqlDataSource dataSource, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Nome) || string.IsNullOrWhiteSpace(request.Cognome))
                return Results.BadRequest(new { Message = "Nome e Cognome sono obbligatori." });

            await using var conn = await dataSource.OpenConnectionAsync(ct);

            await conn.ExecuteAsync(
                "SELECT setval(pg_get_serial_sequence('clienti', 'codcli'), COALESCE((SELECT MAX(codcli) FROM clienti), 0) + 1, false);");

            var creato = await conn.QuerySingleAsync<ClienteDto>(
                $"""
                INSERT INTO clienti (dataskcli, nome, cognome, datanasc, codfis, sesso, indirizzo, citta, prov, cap, tel, cel, flag_privacy, creato_il, aggiornato_il)
                VALUES (NOW(), @Nome, @Cognome, @Datanasc, @Codfis, @Sesso, @Indirizzo, @Citta, @Prov, @Cap, @Tel, @Cel, @FlagPrivacy, NOW(), NOW())
                RETURNING {SelectColumns};
                """,
                new
                {
                    Nome = request.Nome.Trim(),
                    Cognome = request.Cognome.Trim(),
                    request.Datanasc,
                    Codfis = string.IsNullOrWhiteSpace(request.Codfis) ? null : request.Codfis.Trim().ToUpperInvariant(),
                    request.Sesso,
                    Indirizzo = request.Indirizzo?.Trim(),
                    Citta = request.Citta?.Trim(),
                    Prov = string.IsNullOrWhiteSpace(request.Prov) ? null : request.Prov.Trim().ToUpperInvariant(),
                    Cap = request.Cap?.Trim(),
                    Tel = request.Tel?.Trim(),
                    Cel = request.Cel?.Trim(),
                    request.FlagPrivacy
                });

            return Results.Created($"/api/clienti/{creato.Codcli}", creato);
        });

        // 4. MODIFICA CLIENTE
        group.MapPut("/{codcli:int}", async (int codcli, SalvaClienteRequest request, NpgsqlDataSource dataSource, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Nome) || string.IsNullOrWhiteSpace(request.Cognome))
                return Results.BadRequest(new { Message = "Nome e Cognome sono obbligatori." });

            await using var conn = await dataSource.OpenConnectionAsync(ct);

            var aggiornato = await conn.QuerySingleOrDefaultAsync<ClienteDto>(
                $"""
                UPDATE clienti
                SET nome = @Nome,
                    cognome = @Cognome,
                    datanasc = @Datanasc,
                    codfis = @Codfis,
                    sesso = @Sesso,
                    indirizzo = @Indirizzo,
                    citta = @Citta,
                    prov = @Prov,
                    cap = @Cap,
                    tel = @Tel,
                    cel = @Cel,
                    flag_privacy = @FlagPrivacy
                WHERE codcli = @Codcli
                RETURNING {SelectColumns};
                """,
                new
                {
                    Codcli = codcli,
                    Nome = request.Nome.Trim(),
                    Cognome = request.Cognome.Trim(),
                    request.Datanasc,
                    Codfis = string.IsNullOrWhiteSpace(request.Codfis) ? null : request.Codfis.Trim().ToUpperInvariant(),
                    request.Sesso,
                    Indirizzo = request.Indirizzo?.Trim(),
                    Citta = request.Citta?.Trim(),
                    Prov = string.IsNullOrWhiteSpace(request.Prov) ? null : request.Prov.Trim().ToUpperInvariant(),
                    Cap = request.Cap?.Trim(),
                    Tel = request.Tel?.Trim(),
                    Cel = request.Cel?.Trim(),
                    request.FlagPrivacy
                });

            return aggiornato is null
                ? Results.NotFound(new { Message = $"Cliente {codcli} non trovato." })
                : Results.Ok(aggiornato);
        });

        // 5. ELIMINA CLIENTE (solo Titolare)
        group.MapDelete("/{codcli:int}", async (int codcli, NpgsqlDataSource dataSource, CancellationToken ct) =>
        {
            await using var conn = await dataSource.OpenConnectionAsync(ct);
            var righe = await conn.ExecuteAsync("DELETE FROM clienti WHERE codcli = @Codcli;", new { Codcli = codcli });
            return righe == 0 ? Results.NotFound() : Results.NoContent();
        })
        .RequireAuthorization(PolicyNames.SoloTitolare);
    }
}
