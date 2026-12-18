# Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

<#
.SYNOPSIS
Shared by start-pennino.ps1 and stop-pennino.ps1 (dot-sourced): the pid file of the Pennino API and the identity check of the process
it names. A process id may be reused by Windows after a restart or a crash, so the id alone is never trusted: only a dotnet process
whose command line names Klacks.Pennino.Api counts as Pennino's own. Any other content of the pid file is stale and the file is
deleted.
#>

$PenninoApiPidFile = Join-Path $PSScriptRoot '.pennino.pid'
$PenninoApiProcessName = 'dotnet.exe'
$PenninoApiMarker = 'Klacks.Pennino.Api'

function Get-PenninoApiOwnProcess {
    if (-not (Test-Path $PenninoApiPidFile)) { return $null }
    $processId = 0
    $process = $null
    if ([int]::TryParse("$(Get-Content $PenninoApiPidFile -Raw)".Trim(), [ref]$processId) -and $processId -gt 0) {
        $process = Get-CimInstance Win32_Process -Filter "ProcessId = $processId" -ErrorAction SilentlyContinue
    }
    if ($process -and $process.Name -eq $PenninoApiProcessName -and $process.CommandLine -and
        $process.CommandLine.IndexOf($PenninoApiMarker, [StringComparison]::OrdinalIgnoreCase) -ge 0) {
        return $process
    }
    Remove-Item $PenninoApiPidFile -ErrorAction SilentlyContinue
    Write-Host 'Removed a stale Pennino pid file (the process id belongs to no Pennino API).'
    return $null
}
