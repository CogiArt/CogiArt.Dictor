# Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

<#
.SYNOPSIS
Starts Pennino locally on http://127.0.0.1:5090: builds the UI if wwwroot is missing, starts the API in the background
and waits until GET /api/session answers. Writes the API process id to scripts/.pennino.pid for stop-pennino.ps1; a pid file
that names no running Pennino API (pennino-api.ps1) counts as stale and does not stop the start.
Before that it makes sure the local speech service Klacks.Stt runs (pennino-stt.ps1): an existing one on Speech:LocalSttUrl is
used, otherwise it builds and starts its own and installs the speech model once. A speech problem only warns.
.PARAMETER RebuildUi
Build the UI even when wwwroot already exists.
.PARAMETER TimeoutSeconds
How long to wait for the API to answer.
.PARAMETER SttRepo
Folder of the Klacks.Stt source, used only when no Klacks.Stt answers yet.
#>
param(
    [switch]$RebuildUi,
    [int]$TimeoutSeconds = 120,
    [string]$SttRepo = (Join-Path (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) 'Klacks.Stt')
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$apiDir = Join-Path $root 'Klacks.Pennino.Api'
$uiDir = Join-Path $root 'Klacks.Pennino.Ui'
$wwwroot = Join-Path $apiDir 'wwwroot'
$logFile = Join-Path $root 'pennino-api.log'
$url = 'http://127.0.0.1:5090'
$environment = 'Development'

. (Join-Path $PSScriptRoot 'pennino-stt.ps1')
. (Join-Path $PSScriptRoot 'pennino-api.ps1')
Start-PenninoStt -ApiDir $apiDir -Environment $environment -SttRepo $SttRepo

$running = Get-PenninoApiOwnProcess
if ($running) {
    Write-Host "Pennino already runs (PID $($running.ProcessId)) on $url"
    exit 0
}
try {
    if ((Invoke-WebRequest -Uri "$url/api/session" -UseBasicParsing -TimeoutSec 3).StatusCode -eq 200) {
        Write-Host "A Pennino already answers on $url (not started by this script, or its start still runs); starting none."
        exit 0
    }
} catch { }

if ($RebuildUi -or -not (Test-Path (Join-Path $wwwroot 'index.html'))) {
    Write-Host 'Building the UI...'
    Push-Location $uiDir
    try {
        if (-not (Test-Path 'node_modules')) { npm ci }
        npm run build
        if ($LASTEXITCODE -ne 0) { throw 'UI build failed' }
    } finally { Pop-Location }
}

$env:ASPNETCORE_ENVIRONMENT = $environment
$process = Start-Process -FilePath 'dotnet' -ArgumentList @('run', '--project', $apiDir, '--no-launch-profile') `
    -RedirectStandardOutput $logFile -RedirectStandardError "$logFile.err" -WindowStyle Hidden -PassThru
Set-Content -Path $PenninoApiPidFile -Value $process.Id

$deadline = (Get-Date).AddSeconds($TimeoutSeconds)
while ((Get-Date) -lt $deadline) {
    if ($process.HasExited) { throw "Pennino stopped during start, see $logFile" }
    try {
        $response = Invoke-WebRequest -Uri "$url/api/session" -UseBasicParsing -TimeoutSec 3
        if ($response.StatusCode -eq 200) {
            Write-Host "Pennino runs on $url (PID $($process.Id)), log: $logFile"
            exit 0
        }
    } catch { Start-Sleep -Seconds 2 }
}
throw "Pennino did not answer within $TimeoutSeconds s, see $logFile"
