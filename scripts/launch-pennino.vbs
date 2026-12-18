' Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only
' Target of the Pennino Start-menu entry and desktop icon (install-shortcuts.ps1): runs launch-pennino.ps1 with no window at all.

Option Explicit
Dim folder
folder = CreateObject("Scripting.FileSystemObject").GetParentFolderName(WScript.ScriptFullName)
CreateObject("WScript.Shell").Run "pwsh.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -File """ & folder & "\launch-pennino.ps1""", 0, False
