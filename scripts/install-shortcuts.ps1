# Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

<#
.SYNOPSIS
Creates (or renews) the Start-menu entry and the desktop icon "Pennino" for the current user. Both start launch-pennino.vbs with
wscript.exe, which runs launch-pennino.ps1 without any window: server and Klacks.Stt when not running, then the desktop shell.
The shortcuts start in %LOCALAPPDATA%\Klacks.Pennino (created when missing), not in the repository.
Run it once; running it again only rewrites the two shortcuts. A development helper: the Windows installer replaces it later
(docs/plans/2026-12-18-windows-installer.md).
.PARAMETER Remove
Delete the two shortcuts instead.
#>
param([switch]$Remove)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$launcher = Join-Path $PSScriptRoot 'launch-pennino.vbs'
$icon = Join-Path $root 'Klacks.Pennino.Shell\src-tauri\icons\icon.ico'
$wscript = Join-Path $env:SystemRoot 'System32\wscript.exe'
$workFolder = Join-Path $env:LOCALAPPDATA 'Klacks.Pennino'
$name = 'Pennino.lnk'
$description = 'Pennino starten (Server, Sprachdienst und Kreis)'
$targets = @(
    (Join-Path ([Environment]::GetFolderPath('Programs')) $name),
    (Join-Path ([Environment]::GetFolderPath('Desktop')) $name)
)

if ($Remove) {
    foreach ($path in $targets) {
        if (Test-Path $path) {
            Remove-Item $path
            Write-Host "Removed $path"
        }
    }
    exit 0
}

foreach ($required in @($launcher, $icon, $wscript)) {
    if (-not (Test-Path $required)) { throw "Missing: $required" }
}

New-Item -ItemType Directory -Force $workFolder | Out-Null
$shell = New-Object -ComObject WScript.Shell
foreach ($path in $targets) {
    $shortcut = $shell.CreateShortcut($path)
    $shortcut.TargetPath = $wscript
    $shortcut.Arguments = "`"$launcher`""
    $shortcut.WorkingDirectory = $workFolder
    $shortcut.IconLocation = "$icon,0"
    $shortcut.Description = $description
    $shortcut.Save()
    Write-Host "Created $path"
}
