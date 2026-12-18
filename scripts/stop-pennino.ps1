# Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

<#
.SYNOPSIS
Stops the Pennino API started by start-pennino.ps1, using only the process id in scripts/.pennino.pid and its children, and the
Klacks.Stt that start-pennino.ps1 started itself (never one that already ran, e.g. Distill's). The pid is accepted only when it
still names a dotnet process running Klacks.Pennino.Api (pennino-api.ps1); otherwise the stale pid file is deleted and nothing is
stopped.
#>
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'pennino-stt.ps1')
. (Join-Path $PSScriptRoot 'pennino-api.ps1')
try { Stop-PenninoStt } catch { Write-Warning "Klacks.Stt could not be stopped: $($_.Exception.Message)" }
if (-not (Test-Path $PenninoApiPidFile)) {
    Write-Host 'Pennino is not running (no PID file).'
    exit 0
}
$process = Get-PenninoApiOwnProcess
if (-not $process) {
    Write-Host 'Pennino is not running (the PID file named no Pennino API); nothing was stopped.'
    exit 0
}
$processId = $process.ProcessId
$children = Get-CimInstance Win32_Process -Filter "ParentProcessId = $processId" -ErrorAction SilentlyContinue |
    Where-Object { $_.CreationDate -ge $process.CreationDate }
foreach ($child in $children) { Stop-Process -Id $child.ProcessId -Force -ErrorAction SilentlyContinue }
Stop-Process -Id $processId -Force -ErrorAction SilentlyContinue
Remove-Item $PenninoApiPidFile -ErrorAction SilentlyContinue
Write-Host "Pennino stopped (PID $processId)."
