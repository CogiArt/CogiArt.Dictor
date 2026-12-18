# Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

<#
.SYNOPSIS
Starts the Pennino desktop shell (floating circle + text window). Builds it first when the exe is missing or -Rebuild is
given: npm ci (first time), then `tauri build --debug --no-bundle` with two cargo jobs (little RAM on this PC).
.PARAMETER Rebuild
Build even when the exe already exists.
.PARAMETER Open
Show the text window right after the start.
#>
param(
    [switch]$Rebuild,
    [switch]$Open
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$shellDir = Join-Path $root 'Klacks.Pennino.Shell'
$exe = Join-Path $shellDir 'src-tauri\target\debug\pennino-shell.exe'
$cargoBin = Join-Path $env:USERPROFILE '.cargo\bin'
$nodeDir = 'C:\Program Files\nodejs'
$buildJobs = '2'

$running = Get-Process -Name 'pennino-shell' -ErrorAction SilentlyContinue
if ($running) {
    Write-Host "Pennino shell already runs (PID $($running.Id -join ', '))"
    exit 0
}

if ($Rebuild -or -not (Test-Path $exe)) {
    $env:PATH = "$cargoBin;$nodeDir;$env:PATH"
    $env:CARGO_BUILD_JOBS = $buildJobs
    Push-Location $shellDir
    try {
        if (-not (Test-Path (Join-Path $shellDir 'node_modules'))) {
            npm ci
            if ($LASTEXITCODE -ne 0) { throw 'npm ci failed' }
        }
        npx tauri build --debug --no-bundle
        if ($LASTEXITCODE -ne 0) { throw 'tauri build failed' }
    }
    finally {
        Pop-Location
    }
}

$env:PENNINO_SCRIPTS_DIR = $PSScriptRoot
$arguments = @()
if ($Open) { $arguments += '--open' }
$process = if ($arguments.Count -gt 0) {
    Start-Process -FilePath $exe -ArgumentList $arguments -PassThru
} else {
    Start-Process -FilePath $exe -PassThru
}
Write-Host "Pennino shell started (PID $($process.Id)); the × on the circle or the tray menu (Beenden) quits Pennino as a whole."
