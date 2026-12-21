# Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

<#
.SYNOPSIS
Stops the Dictor API started by start-dictor.ps1, using only the process id in scripts/.dictor.pid and its children, and the
Klacks.Stt that start-dictor.ps1 started itself (never one that already ran, e.g. Auditus'). The pid is accepted only when it
still names a dotnet process running CogiArt.Dictor.Api (dictor-api.ps1); otherwise the stale pid file is deleted and nothing is
stopped.
#>
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'dictor-stt.ps1')
. (Join-Path $PSScriptRoot 'dictor-api.ps1')
try { Stop-DictorStt } catch { Write-Warning "Klacks.Stt could not be stopped: $($_.Exception.Message)" }
if (-not (Test-Path $DictorApiPidFile)) {
    Write-Host 'Dictor is not running (no PID file).'
    exit 0
}
$process = Get-DictorApiOwnProcess
if (-not $process) {
    Write-Host 'Dictor is not running (the PID file named no Dictor API); nothing was stopped.'
    exit 0
}
$processId = $process.ProcessId
$children = Get-CimInstance Win32_Process -Filter "ParentProcessId = $processId" -ErrorAction SilentlyContinue |
    Where-Object { $_.CreationDate -ge $process.CreationDate }
foreach ($child in $children) { Stop-Process -Id $child.ProcessId -Force -ErrorAction SilentlyContinue }
Stop-Process -Id $processId -Force -ErrorAction SilentlyContinue
Remove-Item $DictorApiPidFile -ErrorAction SilentlyContinue
Write-Host "Dictor stopped (PID $processId)."
