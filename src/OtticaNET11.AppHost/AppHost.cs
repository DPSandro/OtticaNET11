var builder = DistributedApplication.CreateBuilder(args);

var postgresServer = builder.AddPostgres("postgres");

if (!builder.ExecutionContext.IsPublishMode && Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") != "Testing")
{
    postgresServer.WithDataVolume("otticanet11-pgdata");
}

var postgres = postgresServer.AddDatabase("otticanetdb");

var api = builder.AddDotnetProject("otticanet11-api", "../OtticaNET11.Api/OtticaNET11.Api.csproj")
                 .WithReference(postgres)
                 .WaitFor(postgres);

builder.AddDotnetProject("otticanet11-web", "../OtticaNET11.Web/OtticaNET11.Web.csproj")
       .WithExternalHttpEndpoints()
       .WithReference(api)
       .WaitFor(api);

builder.Build().Run();
