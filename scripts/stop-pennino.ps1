# Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

<#
.SYNOPSIS
Stops the Pennino API started by start-pennino.ps1, using only the process id in scripts/.pennino.pid and its children, and the
Klacks.Stt that start-pennino.ps1 started itself (never one that already ran, e.g. Distill's).
#>
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'pennino-stt.ps1')
try { Stop-PenninoStt } catch { Write-Warning "Klacks.Stt could not be stopped: $($_.Exception.Message)" }
$pidFile = Join-Path $PSScriptRoot '.pennino.pid'
if (-not (Test-Path $pidFile)) {
    Write-Host 'Pennino is not running (no PID file).'
    exit 0
}
$processId = [int](Get-Content $pidFile)
$children = Get-CimInstance Win32_Process -Filter "ParentProcessId = $processId" -ErrorAction SilentlyContinue
foreach ($child in $children) { Stop-Process -Id $child.ProcessId -Force -ErrorAction SilentlyContinue }
Stop-Process -Id $processId -Force -ErrorAction SilentlyContinue
Remove-Item $pidFile
Write-Host "Pennino stopped (PID $processId)."
