# Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

<#
.SYNOPSIS
Starts Dictor locally on http://127.0.0.1:5090: builds the UI if wwwroot is missing, starts the API in the background
and waits until GET /api/session answers. Writes the API process id to scripts/.dictor.pid for stop-dictor.ps1; a pid file
that names no running Dictor API (dictor-api.ps1) counts as stale and does not stop the start.
Before that it makes sure the local speech service Klacks.Stt runs (dictor-stt.ps1): an existing one on Speech:LocalSttUrl is
used, otherwise it builds and starts its own and installs the speech model once. Speech models are downloaded after consent only,
by this script or the server it starts (dictor-stt.ps1). A speech problem only warns.
A missing PowerShell 7, submodule or fitting Node.js ends the start with one sentence, and so does a start that fails on the
database (start-checks.ps1).
.PARAMETER RebuildUi
Build the UI even when wwwroot already exists.
.PARAMETER TimeoutSeconds
How long to wait for the API to answer.
.PARAMETER SttRepo
Folder of the Klacks.Stt source, used only when no Klacks.Stt answers yet.
.PARAMETER DownloadSpeechModel
Download the missing speech models (recognition about 466 MB, voice about 123 MB, from github.com/k2-fsa/sherpa-onnx) without
asking, for runs where nobody can answer.
#>
param(
    [switch]$RebuildUi,
    [int]$TimeoutSeconds = 120,
    [string]$SttRepo = (Join-Path (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) 'Klacks.Stt'),
    [switch]$DownloadSpeechModel
)

$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSVersion.Major -lt 7) {
    Write-Host 'Dictor needs PowerShell 7: install it (winget install Microsoft.PowerShell), then run: pwsh -File scripts\start-dictor.ps1'
    exit 1
}
$root = Split-Path -Parent $PSScriptRoot
if (-not (Test-Path (Join-Path $root 'common\CogiArt.Common\CogiArt.Common.Ui'))) {
    Write-Host "The shared library is missing (submodule common/CogiArt.Common); run in ${root}: git submodule update --init --recursive"
    exit 1
}
$apiDir = Join-Path $root 'CogiArt.Dictor.Api'
$uiDir = Join-Path $root 'CogiArt.Dictor.Ui'
$wwwroot = Join-Path $apiDir 'wwwroot'
$logFile = Join-Path $root 'dictor-api.log'
$url = 'http://127.0.0.1:5090'
$environment = 'Development'

. (Join-Path $PSScriptRoot 'dictor-stt.ps1')
. (Join-Path $PSScriptRoot 'dictor-api.ps1')
. (Join-Path $PSScriptRoot 'start-checks.ps1')
$buildUi = $RebuildUi -or -not (Test-Path (Join-Path $wwwroot 'index.html'))
if ($buildUi) {
    $nodeProblem = Get-NodeProblem -Requirement (Get-NodeRequirement (Join-Path $uiDir 'package.json'))
    if ($nodeProblem) {
        Write-Host $nodeProblem
        exit 1
    }
}
Start-DictorStt -ApiDir $apiDir -Environment $environment -SttRepo $SttRepo -DownloadModel:$DownloadSpeechModel

$running = Get-DictorApiOwnProcess
if ($running) {
    Write-Host "Dictor already runs (PID $($running.ProcessId)) on $url"
    exit 0
}
try {
    if ((Invoke-WebRequest -Uri "$url/api/session" -UseBasicParsing -TimeoutSec 3).StatusCode -eq 200) {
        Write-Host "A Dictor already answers on $url (not started by this script, or its start still runs); starting none."
        exit 0
    }
} catch { }

if ($buildUi) {
    Write-Host 'Building the UI...'
    Install-Packages $uiDir
    Push-Location $uiDir
    try {
        npm run build
        if ($LASTEXITCODE -ne 0) {
            if (-not (Test-OwnPackages $uiDir)) {
                Write-Host "$(Join-Path $uiDir 'node_modules') was not installed by this script and is left as it is; if Node.js changed since, delete that folder and start again."
            }
            throw 'UI build failed'
        }
    } finally { Pop-Location }
}

$env:ASPNETCORE_ENVIRONMENT = $environment
$before = @{}
foreach ($setting in $DictorSttServerSettings.GetEnumerator()) {
    $before[$setting.Key] = [Environment]::GetEnvironmentVariable($setting.Key)
    [Environment]::SetEnvironmentVariable($setting.Key, $setting.Value)
}
$process = Start-Process -FilePath 'dotnet' -ArgumentList @('run', '--project', $apiDir, '--no-launch-profile') `
    -RedirectStandardOutput $logFile -RedirectStandardError "$logFile.err" -WindowStyle Hidden -PassThru
foreach ($name in $before.Keys) { [Environment]::SetEnvironmentVariable($name, $before[$name]) }
Set-Content -Path $DictorApiPidFile -Value $process.Id

$deadline = (Get-Date).AddSeconds($TimeoutSeconds)
while ((Get-Date) -lt $deadline) {
    if ($process.HasExited) {
        Write-Host (Get-StartFailure -App 'Dictor' -LogFile $logFile -Otherwise 'Dictor stopped during start')
        exit 1
    }
    try {
        $response = Invoke-WebRequest -Uri "$url/api/session" -UseBasicParsing -TimeoutSec 3
        if ($response.StatusCode -eq 200) {
            Write-Host "Dictor runs on $url (PID $($process.Id)), log: $logFile"
            exit 0
        }
    } catch { Start-Sleep -Seconds 2 }
}
Write-Host (Get-StartFailure -App 'Dictor' -LogFile $logFile -Otherwise "Dictor did not answer within $TimeoutSeconds s")
exit 1
