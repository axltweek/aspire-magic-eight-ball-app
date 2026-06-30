var builder = DistributedApplication.CreateBuilder(args);

// Compute environment for publishing: makes `aspire publish` emit a
// docker-compose.yaml (+ .env) built from the resources below.
builder.AddDockerComposeEnvironment("env");

// ---- Observability ------------------------------------------------------
// Tempo: trace store (OTLP in on 4317, query API on 3200).
var tempo = builder.AddContainer("tempo", "grafana/tempo", "2.6.1")
    .WithBindMount("../MagicEightBallApp.Infra/observability/tempo.yaml",
                   "/etc/tempo.yaml", isReadOnly: true)
    .WithArgs("-config.file=/etc/tempo.yaml")
    .WithEndpoint(targetPort: 3200, scheme: "http", name: "http")
    .WithEndpoint(targetPort: 4317, scheme: "http", name: "otlp-grpc")
    .WithLifetime(ContainerLifetime.Persistent);

// Loki: log store. Uses the image's default config (OTLP at /otlp/v1/logs,
// filesystem storage) -- no config file needed.
var loki = builder.AddContainer("loki", "grafana/loki", "3.2.1")
    .WithHttpEndpoint(targetPort: 3100, name: "http")
    .WithLifetime(ContainerLifetime.Persistent);

// OTel Collector: receives OTLP from the app -> metrics to Prometheus,
// traces to Tempo, logs to Loki.
var collector = builder.AddContainer("otel-collector", "otel/opentelemetry-collector-contrib", "0.110.0")
    .WithBindMount("../MagicEightBallApp.Infra/observability/otel-collector-config.yaml",
                   "/etc/otelcol-contrib/config.yaml", isReadOnly: true)
    .WithEndpoint(targetPort: 4317, scheme: "http", name: "otlp-grpc")
    .WithEndpoint(targetPort: 4318, scheme: "http", name: "otlp-http")
    .WithEndpoint(targetPort: 8889, scheme: "http", name: "prom")
    .WithEndpoint(targetPort: 8888, scheme: "http", name: "internal")
    .WaitFor(tempo)
    .WaitFor(loki)
    .WithLifetime(ContainerLifetime.Persistent);

var apiService = builder.AddProject<Projects.MagicEightBallApp_ApiService>("apiservice")
    .WithHttpHealthCheck("/health")
    // Route the app's OpenTelemetry to our collector (Aspire resolves the right
    // address for dev vs deployed). NB: Aspire also points OTLP at its dev
    // dashboard by default -- watch the collector logs to confirm data arrives.
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", collector.GetEndpoint("otlp-grpc"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "grpc");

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

// Prometheus: scrapes the collector's re-exposed metrics. External so you can
// inspect scrape targets at /targets.
var prometheus = builder.AddContainer("prometheus", "prom/prometheus", "v2.54.1")
    .WithBindMount("../MagicEightBallApp.Infra/observability/prometheus.yml",
                   "/etc/prometheus/prometheus.yml", isReadOnly: true)
    .WithHttpEndpoint(targetPort: 9090, name: "http")
    .WithExternalHttpEndpoints()
    .WaitFor(collector)
    .WithLifetime(ContainerLifetime.Persistent);

// Grafana: dashboards over Prometheus (datasource + dashboard auto-provisioned).
var grafana = builder.AddContainer("grafana", "grafana/grafana", "11.2.0")
    .WithBindMount("../MagicEightBallApp.Infra/observability/grafana/provisioning",
                   "/etc/grafana/provisioning", isReadOnly: true)
    .WithEnvironment("GF_SECURITY_ADMIN_USER", "admin")
    .WithEnvironment("GF_SECURITY_ADMIN_PASSWORD", "admin")
    .WithEnvironment("GF_USERS_ALLOW_SIGN_UP", "false")
    .WithHttpEndpoint(targetPort: 3000, name: "http")
    .WithExternalHttpEndpoints()
    .WaitFor(prometheus)
    .WithLifetime(ContainerLifetime.Persistent);

builder.Build().Run();
