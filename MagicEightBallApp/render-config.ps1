# Renders observability configs by parsing the SOURCE YAML (config-source/),
# overriding the port-bearing nodes from ports.env (single source of truth),
# and writing the result to generated/. Uses the powershell-yaml module instead
# of text/regex substitution. Runs before the AppHost builds (see .csproj).
param(
    [string]$ObsDir = (Join-Path $PSScriptRoot 'MagicEightBallApp.Infra\observability')
)

if ($PSVersionTable.PSVersion.Major -lt 7) {
    Write-Error "render-config.ps1 needs PowerShell 7+ (current: $($PSVersionTable.PSVersion))"
    exit 1
}
if (-not (Get-Module -ListAvailable -Name powershell-yaml)) {
    Write-Host "Installing powershell-yaml module..."
    Install-Module powershell-yaml -Scope CurrentUser -Force -AllowClobber
}
Import-Module powershell-yaml -Force

# --- ports.env: the single source of truth (KEY=VALUE) ---
$P = @{}
Get-Content (Join-Path $ObsDir 'ports.env') | ForEach-Object {
    $line = $_.Trim()
    if ($line -and -not $line.StartsWith('#') -and $line.Contains('=')) {
        $kv = $line.Split('=', 2)
        $P[$kv[0].Trim()] = [int]$kv[1].Trim()
    }
}

$src = Join-Path $ObsDir 'config-source'
$out = Join-Path $ObsDir 'generated'
New-Item -ItemType Directory -Force -Path $out | Out-Null

function Read-Yaml([string]$name) { Get-Content (Join-Path $src $name) -Raw | ConvertFrom-Yaml }
function Write-Yaml($obj, [string]$name) {
    $obj | ConvertTo-Yaml | Set-Content (Join-Path $out $name) -Encoding UTF8
    Write-Host "rendered $name"
}

# --- OTel Collector ---
$c = Read-Yaml 'otel-collector-config.yaml'
$c.receivers.otlp.protocols.grpc.endpoint   = "0.0.0.0:$($P.OTEL_OTLP_GRPC_PORT)"
$c.receivers.otlp.protocols.http.endpoint   = "0.0.0.0:$($P.OTEL_OTLP_HTTP_PORT)"
$c.exporters.prometheus.endpoint            = "0.0.0.0:$($P.OTEL_PROM_EXPORT_PORT)"
$c.exporters['otlp/tempo'].endpoint         = "tempo:$($P.TEMPO_OTLP_GRPC_PORT)"
$c.exporters['otlphttp/loki'].logs_endpoint = "http://loki:$($P.LOKI_PORT)/otlp/v1/logs"
$c.service.telemetry.metrics.address        = "0.0.0.0:$($P.OTEL_INTERNAL_PORT)"
Write-Yaml $c 'otel-collector-config.yaml'

# --- Prometheus (set each job's scrape target by job name) ---
$pr = Read-Yaml 'prometheus.yml'
foreach ($job in $pr.scrape_configs) {
    switch ($job.job_name) {
        'prometheus'              { $job.static_configs[0].targets = @("localhost:$($P.PROMETHEUS_PORT)") }
        'otel-collector'          { $job.static_configs[0].targets = @("otel-collector:$($P.OTEL_PROM_EXPORT_PORT)") }
        'otel-collector-internal' { $job.static_configs[0].targets = @("otel-collector:$($P.OTEL_INTERNAL_PORT)") }
    }
}
Write-Yaml $pr 'prometheus.yml'

# --- Tempo ---
$t = Read-Yaml 'tempo.yaml'
$t.server.http_listen_port = $P.TEMPO_HTTP_PORT
$t.distributor.receivers.otlp.protocols.grpc.endpoint = "0.0.0.0:$($P.TEMPO_OTLP_GRPC_PORT)"
$t.distributor.receivers.otlp.protocols.http.endpoint = "0.0.0.0:$($P.TEMPO_OTLP_HTTP_PORT)"
Write-Yaml $t 'tempo.yaml'

# --- Grafana datasources (set each url by datasource uid) ---
$g = Read-Yaml 'grafana-datasources.yml'
foreach ($ds in $g.datasources) {
    switch ($ds.uid) {
        'prometheus' { $ds.url = "http://prometheus:$($P.PROMETHEUS_PORT)" }
        'tempo'      { $ds.url = "http://tempo:$($P.TEMPO_HTTP_PORT)" }
        'loki'       { $ds.url = "http://loki:$($P.LOKI_PORT)" }
    }
}
Write-Yaml $g 'grafana-datasources.yml'
