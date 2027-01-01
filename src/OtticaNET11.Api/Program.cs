using System.Text;
using Dapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Npgsql;
using OtticaNET11.Api.Common.Endpoints;
using OtticaNET11.Api.Common.Security;
using OtticaNET11.Api.Data;
using OtticaNET11.Api.Features.Auth;
using OtticaNET11.Api.Features.Clienti;
using OtticaNET11.Api.Features.Contabilita;
using OtticaNET11.Api.Features.Utenti;
using OtticaNET11.Shared.Security;
using Scalar.AspNetCore;

DefaultTypeMap.MatchNamesWithUnderscores = true;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddNpgsqlDataSource("otticanetdb");

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Inserisci il tuo Access Token JWT"
        };
        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
        return Task.CompletedTask;
    });
});

builder.Services.AddSingleton<DbInitializer>();
builder.Services.AddSingleton<JwtTokenGenerator>();
builder.Services.AddHttpClient("MEF_STS");
builder.Services.AddHostedService<TesseraSanitariaSchedulerService>();

var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Configurare 'Jwt:Secret' in User Secrets o variabili d'ambiente.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "OtticaNET11.Api",
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "OtticaNET11.Client",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(PolicyNames.SoloTitolare, p => p.RequireRole(Ruoli.Titolare));
    options.AddPolicy(PolicyNames.AreaClinica, p => p.RequireRole(Ruoli.Titolare, Ruoli.Ottico));
    options.AddPolicy(PolicyNames.VenditaBase, p => p.RequireRole(Ruoli.Titolare, Ruoli.Ottico, Ruoli.Commesso));
});

var app = builder.Build();

// Crea tabelle e primo utente Titolare (admin / Admin123!) all'avvio
using (var scope = app.Services.CreateScope())
{
    var dbInit = scope.ServiceProvider.GetRequiredService<DbInitializer>();
    await dbInit.InitializeAsync();
}

app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health/db", async (NpgsqlDataSource dataSource) =>
{
    await using var conn = await dataSource.OpenConnectionAsync();
    var version = await conn.ExecuteScalarAsync<string>("SELECT version();");
    return Results.Ok(new { Status = "Connected", PostgresVersion = version });
})
.WithTags("Health");

app.MapAllEndpoints();

app.Run();
