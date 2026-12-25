# Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

<#
.SYNOPSIS
Starts the Dictor desktop shell (floating circle + text window). Builds it first when the exe is missing or -Rebuild is
given: npm ci (first time, and again after a Node.js change when this script installed the packages), then
`tauri build --debug --no-bundle` with two cargo jobs (little RAM on this PC). A build needs Rust and Node.js: the one on PATH
when it fits, else the one installed under Program Files.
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
$shellDir = Join-Path $root 'CogiArt.Dictor.Shell'
$exe = Join-Path $shellDir 'src-tauri\target\debug\dictor-shell.exe'
$cargoBin = Join-Path $env:USERPROFILE '.cargo\bin'
$nodeDir = Join-Path $env:ProgramFiles 'nodejs'
$buildJobs = '2'
. (Join-Path $PSScriptRoot 'start-checks.ps1')

$running = Get-Process -Name 'dictor-shell' -ErrorAction SilentlyContinue
if ($running) {
    Write-Host "Dictor shell already runs (PID $($running.Id -join ', '))"
    exit 0
}

if ($Rebuild -or -not (Test-Path $exe)) {
    $env:PATH = "$cargoBin;$env:PATH"
    if (-not (Get-Command cargo -CommandType Application -ErrorAction SilentlyContinue)) {
        Write-Host 'The desktop shell needs Rust and the Visual Studio C++ build tools, and Rust (cargo) was not found: install it from https://rustup.rs and start again (Dictor also works in the browser without the shell).'
        exit 1
    }
    $requirement = Get-NodeRequirement (Join-Path $root 'CogiArt.Dictor.Ui\package.json')
    $nodeProblem = Get-NodeProblem -Requirement $requirement
    if ($nodeProblem -and (Test-Path $nodeDir)) {
        $env:PATH = "$nodeDir;$env:PATH"
        $nodeProblem = Get-NodeProblem -Requirement $requirement
    }
    if ($nodeProblem) {
        Write-Host $nodeProblem
        exit 1
    }
    $env:CARGO_BUILD_JOBS = $buildJobs
    Install-Packages $shellDir
    Push-Location $shellDir
    try {
        npx tauri build --debug --no-bundle
        if ($LASTEXITCODE -ne 0) {
            if (-not (Test-OwnPackages $shellDir)) {
                Write-Host "$(Join-Path $shellDir 'node_modules') was not installed by this script and is left as it is; if Node.js changed since, delete that folder and start again."
            }
            throw 'tauri build failed'
        }
    }
    finally {
        Pop-Location
    }
}

$env:DICTOR_SCRIPTS_DIR = $PSScriptRoot
$arguments = @()
if ($Open) { $arguments += '--open' }
$process = if ($arguments.Count -gt 0) {
    Start-Process -FilePath $exe -ArgumentList $arguments -PassThru
} else {
    Start-Process -FilePath $exe -PassThru
}
Write-Host "Dictor shell started (PID $($process.Id)); the × on the circle or the tray menu (Beenden) quits Dictor as a whole."
