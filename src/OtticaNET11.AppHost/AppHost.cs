var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
                      .WithDataVolume("otticanet11-pgdata")
                      .AddDatabase("otticanetdb");

builder.AddDotnetProject("otticanet11-api", "../OtticaNET11.Api/OtticaNET11.Api.csproj")
       .WithReference(postgres)
       .WaitFor(postgres);

builder.Build().Run();

