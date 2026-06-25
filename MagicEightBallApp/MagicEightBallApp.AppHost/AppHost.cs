var builder = DistributedApplication.CreateBuilder(args);

var apiService = builder.AddProject<Projects.MagicEightBallApp_ApiService>("apiservice")
    .WithHttpHealthCheck("/health");

builder.Build().Run();
