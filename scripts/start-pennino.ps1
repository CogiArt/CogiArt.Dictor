# Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

<#
.SYNOPSIS
Starts Pennino locally on http://127.0.0.1:5090: builds the UI if wwwroot is missing, starts the API in the background
and waits until GET /api/session answers. Writes the API process id to scripts/.pennino.pid for stop-pennino.ps1.
.PARAMETER RebuildUi
Build the UI even when wwwroot already exists.
.PARAMETER TimeoutSeconds
How long to wait for the API to answer.
#>
param(
    [switch]$RebuildUi,
    [int]$TimeoutSeconds = 120
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$apiDir = Join-Path $root 'Klacks.Pennino.Api'
$uiDir = Join-Path $root 'Klacks.Pennino.Ui'
$wwwroot = Join-Path $apiDir 'wwwroot'
$pidFile = Join-Path $PSScriptRoot '.pennino.pid'
$logFile = Join-Path $root 'pennino-api.log'
$url = 'http://127.0.0.1:5090'

if (Test-Path $pidFile) {
    $oldPid = Get-Content $pidFile
    if (Get-Process -Id $oldPid -ErrorAction SilentlyContinue) {
        Write-Host "Pennino already runs (PID $oldPid) on $url"
        exit 0
    }
    Remove-Item $pidFile
}

if ($RebuildUi -or -not (Test-Path (Join-Path $wwwroot 'index.html'))) {
    Write-Host 'Building the UI...'
    Push-Location $uiDir
    try {
        if (-not (Test-Path 'node_modules')) { npm ci }
        npm run build
        if ($LASTEXITCODE -ne 0) { throw 'UI build failed' }
    } finally { Pop-Location }
}

$env:ASPNETCORE_ENVIRONMENT = 'Development'
$process = Start-Process -FilePath 'dotnet' -ArgumentList @('run', '--project', $apiDir, '--no-launch-profile') `
    -RedirectStandardOutput $logFile -RedirectStandardError "$logFile.err" -WindowStyle Hidden -PassThru
Set-Content -Path $pidFile -Value $process.Id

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
