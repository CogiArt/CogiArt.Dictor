# Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

<#
.SYNOPSIS
Shared by start-dictor.ps1 and stop-dictor.ps1 (dot-sourced): the pid file of the Dictor API and the identity check of the process
it names. A process id may be reused by Windows after a restart or a crash, so the id alone is never trusted: only a dotnet process
whose command line names CogiArt.Dictor.Api counts as Dictor's own. Any other content of the pid file is stale and the file is
deleted.
#>

$DictorApiPidFile = Join-Path $PSScriptRoot '.dictor.pid'
$DictorApiProcessName = 'dotnet.exe'
$DictorApiMarker = 'CogiArt.Dictor.Api'

function Get-DictorApiOwnProcess {
    if (-not (Test-Path $DictorApiPidFile)) { return $null }
    $processId = 0
    $process = $null
    if ([int]::TryParse("$(Get-Content $DictorApiPidFile -Raw)".Trim(), [ref]$processId) -and $processId -gt 0) {
        $process = Get-CimInstance Win32_Process -Filter "ProcessId = $processId" -ErrorAction SilentlyContinue
    }
    if ($process -and $process.Name -eq $DictorApiProcessName -and $process.CommandLine -and
        $process.CommandLine.IndexOf($DictorApiMarker, [StringComparison]::OrdinalIgnoreCase) -ge 0) {
        return $process
    }
    Remove-Item $DictorApiPidFile -ErrorAction SilentlyContinue
    Write-Host 'Removed a stale Dictor pid file (the process id belongs to no Dictor API).'
    return $null
}
