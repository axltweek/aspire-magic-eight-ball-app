# Builds the custom Linux base image the edge gateway is FROM (linux-base:latest),
# from the in-repo MagicEightBallApp.Infra/base folder (no external repo dependency).
# Run before: aspire run / aspire publish / aspire deploy.
param(
    [string]$BasePath = (Join-Path $PSScriptRoot 'MagicEightBallApp.Infra\base'),
    [string]$Tag = 'linux-base:latest',
    [switch]$Force
)
$exists = docker images -q $Tag
if ($exists -and -not $Force) {
    Write-Host "Base image '$Tag' already present - skipping (use -Force to rebuild)."
} else {
    Write-Host "Building base image '$Tag' from $BasePath ..."
    docker build -t $Tag $BasePath
}
