var builder = DistributedApplication.CreateBuilder(args);

var apiService = builder.AddProject<Projects.MagicEightBallApp_ApiService>("apiservice")
    .WithHttpHealthCheck("/health");

var frontendService = builder.AddViteApp("web", "../MagicEightBallApp.Web")
    .WithReference(apiService)
    .WaitFor(apiService)
    .WithExternalHttpEndpoints();

builder.Build().Run();
