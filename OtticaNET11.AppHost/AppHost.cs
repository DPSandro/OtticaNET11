var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("otticanet11-api", "../OtticaNET11.Api/OtticaNET11.Api.csproj");

builder.Build().Run();
