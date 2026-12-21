using Dapper;
using Npgsql;
using Scalar.AspNetCore;

DefaultTypeMap.MatchNamesWithUnderscores = true;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddNpgsqlDataSource("otticanetdb");
builder.Services.AddOpenApi();

var app = builder.Build();

app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// Endpoint di verifica rapida della connessione PostgreSQL tramite Dapper
app.MapGet("/api/health/db", async (NpgsqlDataSource dataSource) =>
{
    await using var conn = await dataSource.OpenConnectionAsync();
    var version = await conn.ExecuteScalarAsync<string>("SELECT version();");
    return Results.Ok(new { Status = "Connected", PostgresVersion = version });
})
.WithTags("Health");

app.Run();
