var builder = DistributedApplication.CreateBuilder(args);

var postgresServer = builder.AddPostgres("postgres");

if (!builder.ExecutionContext.IsPublishMode && Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") != "Testing")
{
    postgresServer.WithDataVolume("otticanet11-pgdata");
}

var postgres = postgresServer.AddDatabase("otticanetdb");

builder.AddDotnetProject("otticanet11-api", "../OtticaNET11.Api/OtticaNET11.Api.csproj")
       .WithReference(postgres)
       .WaitFor(postgres);

builder.Build().Run();
