var builder = DistributedApplication.CreateBuilder(args);

// Compute environment for publishing: makes `aspire publish` emit a
// docker-compose.yaml (+ .env) built from the resources below.
builder.AddDockerComposeEnvironment("env");

var apiService = builder.AddProject<Projects.MagicEightBallApp_ApiService>("apiservice")
    .WithHttpHealthCheck("/health");

// AddJavaScriptApp (not AddViteApp) so we can pin the internal port: it runs
// the same dev/build npm scripts, but lets us own the http endpoint.
// WithHttpEndpoint(port, env: "PORT") fixes the container/dev port at 8080 and
// passes it to the app via PORT -> nginx (listen ${PORT}) and the generated
// compose mapping all line up on a value we chose, not an implicit one.
// Internal now (no WithExternalHttpEndpoints): only the gateway is public.
var frontendService = builder.AddJavaScriptApp("web", "../MagicEightBallApp.Web")
    .WithHttpEndpoint(port: 7575, targetPort: 7676, env: "PORT")
    .WithReference(apiService)
    .WaitFor(apiService);

// Edge = our custom Linux distro (nginx) as the single public entry point.
// Routes / -> web (SPA) and /api -> apiservice across the Aspire network.
// FROM linux-base:latest -> run ./build-base.ps1 before run/publish/deploy.
var edge = builder.AddDockerfile("edge", "../MagicEightBallApp.Infra/edge")
    .WithHttpEndpoint(targetPort: 8080, env: "PORT")
    .WithReference(frontendService)
    .WithReference(apiService)
    .WaitFor(frontendService)
    .WaitFor(apiService)
    .WithExternalHttpEndpoints();

builder.Build().Run();
