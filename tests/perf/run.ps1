<#
.SYNOPSIS
  Runs one k6 test and saves an HTML dashboard report and a JSON summary under results\.
.EXAMPLE
  .\run.ps1 smoke
.EXAMPLE
  .\run.ps1 load -Vus 1000 -Env RAMP=2m,HOLD=10m
#>
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidateSet('smoke', 'load', 'stress', 'spike', 'breakpoint', 'soak', 'websocket')]
    [string]$Test,
    [int]$Vus,
    [string]$BaseUrl = 'http://localhost:8090',
    # Extra script settings, e.g. -Env RAMP=2m,HOLD=10m
    [string[]]$Env = @(),
    # Live dashboard at http://localhost:5665. k6 does not finish while a browser tab on it stays open, so it is off by default.
    [switch]$Live
)

$ErrorActionPreference = 'Stop'

if (-not (Get-Command k6 -ErrorAction SilentlyContinue)) {
    throw 'k6 is not on PATH. Install it with: winget install GrafanaLabs.k6 (then open a new terminal).'
}

$results = Join-Path $PSScriptRoot 'results'
New-Item -ItemType Directory -Force $results | Out-Null
$name = '{0}-{1}' -f $Test, (Get-Date -Format 'yyyyMMdd-HHmmss')

$arguments = @('run', '-e', "BASE_URL=$BaseUrl", '--summary-export', (Join-Path $results "$name.json"))
if ($Vus) { $arguments += @('-e', "VUS=$Vus") }
foreach ($pair in $Env) { $arguments += @('-e', $pair) }
$arguments += (Join-Path $PSScriptRoot "scripts\$Test.js")

# The HTML report is exported when the test ends; port -1 means no live web server.
$env:K6_WEB_DASHBOARD = 'true'
$env:K6_WEB_DASHBOARD_PORT = if ($Live) { '5665' } else { '-1' }
$env:K6_WEB_DASHBOARD_EXPORT = Join-Path $results "$name.html"
# Short runs still need a few data points for the report's charts.
$env:K6_WEB_DASHBOARD_PERIOD = '5s'

& k6 @arguments
$code = $LASTEXITCODE
Write-Host "Report: $($env:K6_WEB_DASHBOARD_EXPORT)"
# 0 = all thresholds passed, 99 = a threshold failed.
exit $code
