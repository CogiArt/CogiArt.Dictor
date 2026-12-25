# Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

<#
.SYNOPSIS
Helpers of start-dictor.ps1 and stop-dictor.ps1 for the local speech service Klacks.Stt (dot-source this file).
Start-DictorStt reads Speech:LocalSttUrl like the API (appsettings.json, appsettings.<environment>.json, then the environment
variable Speech__LocalSttUrl). Empty: nothing to do. Not a loopback address: only a warning. A service that already answers on
/health is used as it is (one Stt per PC, e.g. Auditus' CogiArtAuditusStt). Otherwise it publishes Klacks.Stt from the local
repository (only when the commit changed) into %LOCALAPPDATA%\CogiArt.Dictor\stt, starts it hidden on that loopback address,
records its process id. Models are downloaded after consent only: the script names what is missing with size and source and asks,
and where nobody can be asked the consent is the switch (start-dictor.ps1 -DownloadSpeechModel). After the yes it installs exactly
the named models, also into a service another app started. The server loads no model by itself (Speech:AutoInstallModels is off);
without consent the missing ones stay to be loaded in the settings under "Speech". Stop-DictorStt stops only the Stt this script
started.
A failure never stops Dictor: every problem ends in a warning.
#>

$DictorSttModelId = 'parakeet-tdt-0.6b-v3-int8'
# Sizes of the archives in bytes, named in MB of 1,000,000 bytes like the settings card of CogiArt.Common.
$DictorSttModelBytes = 487638082
$DictorSttModelSource = 'https://github.com/HeribertG/Klacks.Stt/releases/tag/speech-model-parakeet-tdt-0.6b-v3-int8-r1'
$DictorSttVoiceModelId = 'supertonic-3-int8'
$DictorSttVoiceModelBytes = 128774318
$DictorSttVoiceModelSource = 'github.com/k2-fsa/sherpa-onnx'
$DictorSttProvisionalModels = 'C:\KlacksStt\models'
$DictorSttRoot = Join-Path $env:LOCALAPPDATA 'CogiArt.Dictor\stt'
$DictorSttPidFile = Join-Path $DictorSttRoot 'stt.pid'
$DictorSttExe = 'Klacks.Stt.exe'

function ConvertTo-DictorSttMb {
    param([long]$Bytes)
    return [int][Math]::Round($Bytes / 1000000)
}

function Get-DictorSttUrl {
    param([string]$ApiDir, [string]$Environment)
    $value = $null
    foreach ($name in @('appsettings.json', "appsettings.$Environment.json")) {
        $file = Join-Path $ApiDir $name
        if (-not (Test-Path $file)) { continue }
        $json = Get-Content $file -Raw | ConvertFrom-Json -AsHashtable
        if ($json.ContainsKey('Speech') -and $json.Speech -is [hashtable] -and $json.Speech.ContainsKey('LocalSttUrl')) {
            $value = [string]$json.Speech.LocalSttUrl
        }
    }
    $variables = [Environment]::GetEnvironmentVariables()
    if ($variables.Contains('Speech__LocalSttUrl')) { $value = [string]$variables['Speech__LocalSttUrl'] }
    if ([string]::IsNullOrWhiteSpace($value)) { return $null }
    return $value.Trim()
}

function Test-DictorSttHealth {
    param([string]$BaseUrl)
    try {
        $response = Invoke-WebRequest -Uri ($BaseUrl.TrimEnd('/') + '/health') -UseBasicParsing -TimeoutSec 3
        return $response.StatusCode -eq 200
    } catch { return $false }
}

function Get-DictorSttOwnProcess {
    if (-not (Test-Path $DictorSttPidFile)) { return $null }
    $processId = 0
    if (-not [int]::TryParse([string](Get-Content $DictorSttPidFile -Raw).Trim(), [ref]$processId)) { return $null }
    $process = Get-CimInstance Win32_Process -Filter "ProcessId = $processId" -ErrorAction SilentlyContinue
    $expected = Join-Path $DictorSttRoot 'app-'
    if ($process -and $process.Name -eq $DictorSttExe -and $process.CommandLine -and
        $process.CommandLine.IndexOf($expected, [StringComparison]::OrdinalIgnoreCase) -ge 0) {
        return $process
    }
    return $null
}

function Install-DictorSttBuild {
    param([string]$SttRepo)
    if (-not (Test-Path (Join-Path $SttRepo 'Klacks.Stt\Klacks.Stt.csproj'))) {
        throw "Klacks.Stt source not found at $SttRepo"
    }
    $commit = (git -C $SttRepo rev-parse HEAD).Trim()
    if ($LASTEXITCODE -ne 0 -or -not $commit) { throw "git rev-parse failed in $SttRepo" }
    $app = Join-Path $DictorSttRoot "app-$($commit.Substring(0, 12))"
    $stamp = Join-Path $app '.source-commit'
    if ((Test-Path (Join-Path $app $DictorSttExe)) -and (Test-Path $stamp) -and ((Get-Content $stamp) -eq $commit)) {
        return $app
    }
    $rid = if ([System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture -eq 'Arm64') { 'win-arm64' } else { 'win-x64' }
    Write-Host "Building Klacks.Stt $($commit.Substring(0, 12)) for $rid (first start or new commit, a few minutes)..."
    $work = Join-Path $DictorSttRoot 'build'
    if (Test-Path $work) { Remove-Item $work -Recurse -Force }
    New-Item -ItemType Directory -Force $work | Out-Null
    $zip = Join-Path $work 'source.zip'
    git -C $SttRepo archive --format=zip -o $zip $commit
    if ($LASTEXITCODE -ne 0) { throw 'git archive of Klacks.Stt failed' }
    $source = Join-Path $work 'src'
    Expand-Archive -Path $zip -DestinationPath $source
    if (Test-Path $app) { Remove-Item $app -Recurse -Force }
    dotnet publish (Join-Path $source 'Klacks.Stt\Klacks.Stt.csproj') -c Release -r $rid --self-contained false -o $app `
        -m:1 -p:UseSharedCompilation=false -nologo -v quiet | Out-Host
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish of Klacks.Stt failed' }
    if (-not (Test-Path (Join-Path $app $DictorSttExe))) { throw "The Klacks.Stt publish has no $DictorSttExe" }
    Get-ChildItem $app -Filter 'appsettings.*.json' | Remove-Item -Force
    Set-Content -Path $stamp -Value $commit
    Remove-Item $work -Recurse -Force
    Get-ChildItem $DictorSttRoot -Directory -Filter 'app-*' | Where-Object { $_.FullName -ne $app } |
        ForEach-Object { Remove-Item $_.FullName -Recurse -Force -ErrorAction SilentlyContinue }
    return $app
}

function Test-DictorSttCanAsk {
    return [Environment]::UserInteractive -and -not [Console]::IsInputRedirected
}

function Confirm-DictorSttDownload {
    param([string]$What, [switch]$Download)
    if ($Download) { return $true }
    if (Test-DictorSttCanAsk) {
        $answer = $null
        try { $answer = Read-Host "Speech on this PC needs $What. Download now? [y/N]" } catch { }
        if ($null -ne $answer) {
            if ($answer -match '^\s*(y|yes|j|ja)\s*$') { return $true }
            Write-Host 'Not downloaded: you are asked again at a later start.'
            return $false
        }
    }
    Write-Host "Not downloaded without your consent: $What. To allow it use the settings of Dictor under Speech, or stop Dictor and run: pwsh -File scripts\start-dictor.ps1 -DownloadSpeechModel"
    return $false
}

function Resolve-DictorSttModels {
    param([string]$BaseUrl, [string]$ModelDirectory, [int]$TimeoutMinutes, [switch]$Download)
    try {
        $installed = @((Invoke-RestMethod -Uri ($BaseUrl.TrimEnd('/') + '/v1/models') -TimeoutSec 10).data.id)
    } catch {
        Write-Host 'The speech service does not list its models: nothing is downloaded. Dictor offers missing ones in its settings under Speech.'
        return
    }
    $missing = @()
    if ($installed -notcontains $DictorSttModelId) {
        $missing += @{ Id = $DictorSttModelId; Bytes = $DictorSttModelBytes; Text = "the recognition model $DictorSttModelId (about $(ConvertTo-DictorSttMb $DictorSttModelBytes) MB, from $DictorSttModelSource)" }
    }
    if ($installed -notcontains $DictorSttVoiceModelId) {
        $missing += @{ Id = $DictorSttVoiceModelId; Bytes = $DictorSttVoiceModelBytes; Text = "the voice model $DictorSttVoiceModelId (about $(ConvertTo-DictorSttMb $DictorSttVoiceModelBytes) MB, from $DictorSttVoiceModelSource)" }
    }
    if (-not $missing) { return }
    $what = ($missing | ForEach-Object { $_.Text }) -join ' and '
    if ($missing.Count -gt 1) {
        $what += ", together about $(ConvertTo-DictorSttMb ($missing | ForEach-Object { $_.Bytes } | Measure-Object -Sum).Sum) MB"
    }
    if (-not (Confirm-DictorSttDownload -What $what -Download:$Download)) { return }
    foreach ($model in $missing) {
        Install-DictorSttModel -BaseUrl $BaseUrl -ModelId $model.Id -SizeMb (ConvertTo-DictorSttMb $model.Bytes) -ModelDirectory $ModelDirectory -TimeoutMinutes $TimeoutMinutes
    }
}

function Install-DictorSttModel {
    param([string]$BaseUrl, [string]$ModelId, [int]$SizeMb, [string]$ModelDirectory, [int]$TimeoutMinutes)
    Write-Host "Installing the speech model $ModelId (about $SizeMb MB, checked by Klacks.Stt)..."
    $installUrl = $BaseUrl.TrimEnd('/') + "/v1/models/$ModelId"
    $timeoutSeconds = $TimeoutMinutes * 60
    $job = Start-ThreadJob -ScriptBlock {
        param($url, $timeout)
        (Invoke-WebRequest -Uri $url -Method Post -UseBasicParsing -TimeoutSec $timeout).StatusCode
    } -ArgumentList $installUrl, $timeoutSeconds
    $before = if (-not $ModelDirectory) { 0 } else { (Get-ChildItem $ModelDirectory -Recurse -File -ErrorAction SilentlyContinue | Measure-Object Length -Sum).Sum }
    $deadline = (Get-Date).AddSeconds($timeoutSeconds + 30)
    while ($job.State -in 'NotStarted', 'Running' -and (Get-Date) -lt $deadline) {
        Start-Sleep -Seconds 5
        if (-not $ModelDirectory) { Write-Host '  still loading...'; continue }
        $now = (Get-ChildItem $ModelDirectory -Recurse -File -ErrorAction SilentlyContinue | Measure-Object Length -Sum).Sum
        Write-Host ("  {0:N0} MB written so far" -f ([Math]::Max(0, $now - $before) / 1MB))
    }
    if ($job.State -in 'NotStarted', 'Running') { Stop-Job $job }
    $result = Receive-Job $job -ErrorAction SilentlyContinue -ErrorVariable installError
    Remove-Job $job -Force
    if ($result -in 200, 201) {
        Write-Host "Speech model $ModelId installed."
        return
    }
    $reason = if ($installError) { $installError[0].ToString() -replace '\s+', ' ' } else { "no answer within $TimeoutMinutes min" }
    Write-Warning "The speech model $ModelId could not be installed ($reason). It can be loaded in the settings of Dictor under Speech; a later start asks again."
}
function Start-DictorStt {
    param([string]$ApiDir, [string]$Environment, [string]$SttRepo, [int]$TimeoutSeconds = 120, [int]$ModelTimeoutMinutes = 20,
        [switch]$DownloadModel)
    try {
        $url = Get-DictorSttUrl -ApiDir $ApiDir -Environment $Environment
        if (-not $url) {
            Write-Host 'Speech:LocalSttUrl is empty: Dictor runs without a local speech service.'
            return
        }
        $address = $null
        if (-not [uri]::TryCreate($url, [UriKind]::Absolute, [ref]$address)) {
            Write-Warning "Speech:LocalSttUrl '$url' is not an absolute address; Klacks.Stt is not started."
            return
        }
        if (-not $address.IsLoopback) {
            Write-Warning "Speech:LocalSttUrl $url is not on this PC; Dictor starts no Klacks.Stt for it."
            return
        }
        if (Test-DictorSttHealth $url) {
            $own = Get-DictorSttOwnProcess
            if ($own) {
                Write-Host "Klacks.Stt of this script already runs on $url (PID $($own.ProcessId))."
                Resolve-DictorSttModels -BaseUrl $url -ModelDirectory (Get-Content (Join-Path $DictorSttRoot 'stt.models') -ErrorAction SilentlyContinue) -TimeoutMinutes $ModelTimeoutMinutes -Download:$DownloadModel
            } else {
                Write-Host "A Klacks.Stt already answers on $url; Dictor uses it and starts none (one Stt per PC)."
                Resolve-DictorSttModels -BaseUrl $url -TimeoutMinutes $ModelTimeoutMinutes -Download:$DownloadModel
            }
            return
        }
        if ($address.Scheme -ne 'http') {
            Write-Warning "Speech:LocalSttUrl $url uses $($address.Scheme); the start script runs Klacks.Stt only on plain http loopback."
            return
        }
        $busy = Get-NetTCPConnection -LocalPort $address.Port -State Listen -ErrorAction SilentlyContinue
        if ($busy) {
            Write-Warning "Port $($address.Port) is taken by another program (PID $($busy[0].OwningProcess)) but does not answer like Klacks.Stt; none is started."
            return
        }
        New-Item -ItemType Directory -Force $DictorSttRoot | Out-Null
        $own = Get-DictorSttOwnProcess
        if ($own) {
            Stop-Process -Id $own.ProcessId -Force -ErrorAction SilentlyContinue
        }
        $app = Install-DictorSttBuild -SttRepo $SttRepo
        $models = if (Test-Path $DictorSttProvisionalModels) { $DictorSttProvisionalModels } else { Join-Path $DictorSttRoot 'models' }
        New-Item -ItemType Directory -Force $models | Out-Null
        $listen = $address.GetLeftPart([UriPartial]::Authority)
        $log = Join-Path $DictorSttRoot 'stt.log'
        $process = Start-Process -FilePath (Join-Path $app $DictorSttExe) -WorkingDirectory $app -WindowStyle Hidden -PassThru `
            -RedirectStandardOutput $log -RedirectStandardError "$log.err" -Environment @{
                ASPNETCORE_ENVIRONMENT = 'Production'
                DOTNET_ENVIRONMENT = 'Production'
                ASPNETCORE_URLS = $listen
                AllowedHosts = 'localhost;127.0.0.1;[::1]'
                Stt__ModelDirectory = $models
                Stt__ApiKey = ''
                Stt__ClientKeyFile = ''
            }
        Set-Content -Path $DictorSttPidFile -Value $process.Id
        Set-Content -Path (Join-Path $DictorSttRoot 'stt.models') -Value $models
        $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
        while (-not (Test-DictorSttHealth $url)) {
            if ($process.HasExited) { throw "Klacks.Stt stopped during start, see $log.err" }
            if ((Get-Date) -gt $deadline) { throw "Klacks.Stt did not answer within $TimeoutSeconds s, see $log" }
            Start-Sleep -Seconds 1
        }
        Write-Host "Klacks.Stt runs on $listen (PID $($process.Id)), models: $models, log: $log"
        Resolve-DictorSttModels -BaseUrl $url -ModelDirectory $models -TimeoutMinutes $ModelTimeoutMinutes -Download:$DownloadModel
    } catch {
        Write-Warning "Klacks.Stt was not started: $($_.Exception.Message). Dictor starts anyway; dictation needs a cloud model meanwhile."
    }
}

function Stop-DictorStt {
    if (-not (Test-Path $DictorSttPidFile)) { return }
    $own = Get-DictorSttOwnProcess
    if ($own) {
        Stop-Process -Id $own.ProcessId -Force -ErrorAction SilentlyContinue
        Write-Host "Klacks.Stt stopped (PID $($own.ProcessId))."
    } else {
        Write-Host 'The recorded Klacks.Stt no longer runs (or is not the one this script started); nothing stopped.'
    }
    Remove-Item $DictorSttPidFile -ErrorAction SilentlyContinue
}
