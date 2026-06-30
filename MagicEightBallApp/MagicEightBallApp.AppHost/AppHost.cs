var builder = DistributedApplication.CreateBuilder(args);

// ---- ports: single source of truth -------------------------------------
// render-config.ps1 substitutes these same values into the *.yaml configs from
// ports.env; here the AppHost reads that same file so its endpoint ports match
// what the containers actually listen on. One file, both worlds.
var ports = File.ReadAllLines(
        Path.Combine(builder.AppHostDirectory, "..", "MagicEightBallApp.Infra", "observability", "ports.env"))
    .Select(l => l.Trim())
    .Where(l => l.Length > 0 && !l.StartsWith('#') && l.Contains('='))
    .Select(l => l.Split('=', 2))
    .ToDictionary(p => p[0].Trim(), p => int.Parse(p[1].Trim()));
int Port(string key) => ports[key];

// Compute environment for publishing: makes `aspire publish` emit a
// docker-compose.yaml (+ .env) from the resources below. The Compose publisher
// points every app's OTLP endpoint at its bundled dashboard (dotnet/aspire#11298);
// ConfigureComposeFile repoints them back to our collector -- in-process, only
// when publishing -- so a single `aspire deploy` yields a correct stack.
builder.AddDockerComposeEnvironment("env")
    .WithDashboard(enabled: false)
    .ConfigureComposeFile(file =>
    {
        var collectorEndpoint = $"http://otel-collector:{Port("OTEL_OTLP_GRPC_PORT")}";
        foreach (var service in file.Services.Values)
        {
            if (service.Environment?.ContainsKey("OTEL_EXPORTER_OTLP_ENDPOINT") == true)
            {
                service.Environment["OTEL_EXPORTER_OTLP_ENDPOINT"] = collectorEndpoint;
            }
        }
    });

// ---- Observability ------------------------------------------------------
// Tempo: trace store (OTLP in on 4317, query API on 3200).
var tempo = builder.AddContainer("tempo", "grafana/tempo", "2.6.1")
    .WithBindMount("../MagicEightBallApp.Infra/observability/generated/tempo.yaml",
                   "/etc/tempo.yaml", isReadOnly: true)
    .WithArgs("-config.file=/etc/tempo.yaml")
    .WithEndpoint(targetPort: Port("TEMPO_HTTP_PORT"), scheme: "http", name: "http")
    .WithEndpoint(targetPort: Port("TEMPO_OTLP_GRPC_PORT"), scheme: "http", name: "otlp-grpc")
    .WithLifetime(ContainerLifetime.Persistent);

// Loki: log store. Uses the image's default config (OTLP at /otlp/v1/logs,
// filesystem storage) -- no config file needed.
var loki = builder.AddContainer("loki", "grafana/loki", "3.2.1")
    .WithHttpEndpoint(targetPort: Port("LOKI_PORT"), name: "http")
    .WithLifetime(ContainerLifetime.Persistent);

// OTel Collector: receives OTLP from the app -> metrics to Prometheus,
// traces to Tempo, logs to Loki.
var collector = builder.AddContainer("otel-collector", "otel/opentelemetry-collector-contrib", "0.110.0")
    .WithBindMount("../MagicEightBallApp.Infra/observability/generated/otel-collector-config.yaml",
                   "/etc/otelcol-contrib/config.yaml", isReadOnly: true)
    .WithEndpoint(targetPort: Port("OTEL_OTLP_GRPC_PORT"), scheme: "http", name: "otlp-grpc")
    .WithEndpoint(targetPort: Port("OTEL_OTLP_HTTP_PORT"), scheme: "http", name: "otlp-http")
    .WithEndpoint(targetPort: Port("OTEL_PROM_EXPORT_PORT"), scheme: "http", name: "prom")
    .WithEndpoint(targetPort: Port("OTEL_INTERNAL_PORT"), scheme: "http", name: "internal")
    .WaitFor(tempo)
    .WaitFor(loki)
    .WithLifetime(ContainerLifetime.Persistent);

var apiService = builder.AddProject<Projects.MagicEightBallApp_ApiService>("apiservice")
    .WithHttpHealthCheck("/health")
    // Route the app's OpenTelemetry to our collector. This wins in dev; at
    // publish time the Compose environment overrides it with its bundled
    // dashboard (dotnet/aspire#11298), which the ConfigureComposeFile hook above
    // repoints back to the collector.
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
    .WithBindMount("../MagicEightBallApp.Infra/observability/generated/prometheus.yml",
                   "/etc/prometheus/prometheus.yml", isReadOnly: true)
    .WithArgs(
        "--config.file=/etc/prometheus/prometheus.yml",
        "--storage.tsdb.path=/prometheus",
        $"--web.listen-address=:{Port("PROMETHEUS_PORT")}")
    .WithHttpEndpoint(targetPort: Port("PROMETHEUS_PORT"), name: "http")
    .WithExternalHttpEndpoints()
    .WaitFor(collector)
    .WithLifetime(ContainerLifetime.Persistent);

// Grafana: dashboards over Prometheus (datasource + dashboard auto-provisioned).
var grafana = builder.AddContainer("grafana", "grafana/grafana", "11.2.0")
    .WithBindMount("../MagicEightBallApp.Infra/observability/generated/grafana-datasources.yml",
                   "/etc/grafana/provisioning/datasources/datasources.yml", isReadOnly: true)
    .WithBindMount("../MagicEightBallApp.Infra/observability/grafana-dashboards/dashboards.yml",
                   "/etc/grafana/provisioning/dashboards/dashboards.yml", isReadOnly: true)
    .WithBindMount("../MagicEightBallApp.Infra/observability/grafana-dashboards/pipeline-health.json",
                   "/etc/grafana/provisioning/dashboards/pipeline-health.json", isReadOnly: true)
    .WithEnvironment("GF_SECURITY_ADMIN_USER", "admin")
    .WithEnvironment("GF_SECURITY_ADMIN_PASSWORD", "admin")
    .WithEnvironment("GF_USERS_ALLOW_SIGN_UP", "false")
    .WithEnvironment("GF_SERVER_HTTP_PORT", Port("GRAFANA_PORT").ToString())
    .WithHttpEndpoint(targetPort: Port("GRAFANA_PORT"), name: "http")
    .WithExternalHttpEndpoints()
    .WaitFor(prometheus)
    .WithLifetime(ContainerLifetime.Persistent);

builder.Build().Run();
