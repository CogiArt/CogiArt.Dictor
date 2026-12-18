# Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

<#
.SYNOPSIS
Starts Pennino as a whole without a visible window, for the Start-menu entry and the desktop icon (through launch-pennino.vbs,
set up by install-shortcuts.ps1): the API and Klacks.Stt by start-pennino.ps1 (each only when not yet running), then the desktop
shell by start-shell.ps1 (only when not yet running; a running shell keeps showing its circle or bar). A failing server start only
leaves a note in the log; the shell starts anyway and shows the server as unreachable. Everything is written to pennino-launch.log
in the repository folder. The shell learns the scripts folder from PENNINO_SCRIPTS_DIR, so its quit can run stop-pennino.ps1.
#>
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$log = Join-Path $root 'pennino-launch.log'
$env:PENNINO_SCRIPTS_DIR = $PSScriptRoot

function Write-LaunchLog {
    param([string]$Text)
    Add-Content -Path $log -Value ("{0:yyyy-MM-dd HH:mm:ss} {1}" -f (Get-Date), $Text)
}

Write-LaunchLog 'Launch requested.'
try {
    & (Join-Path $PSScriptRoot 'start-pennino.ps1') *>&1 | ForEach-Object { Write-LaunchLog "server: $_" }
} catch {
    Write-LaunchLog "server: start failed: $($_.Exception.Message)"
}
try {
    & (Join-Path $PSScriptRoot 'start-shell.ps1') *>&1 | ForEach-Object { Write-LaunchLog "shell: $_" }
} catch {
    Write-LaunchLog "shell: start failed: $($_.Exception.Message)"
}
Write-LaunchLog 'Launch done.'
