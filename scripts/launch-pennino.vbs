' Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only
' Target of the Pennino Start-menu entry and desktop icon (install-shortcuts.ps1): runs launch-pennino.ps1 with no window at all.
' PowerShell by its absolute path (7, else Windows PowerShell), never by a search of PATH or the working folder; the working folder
' is %LOCALAPPDATA%\Klacks.Pennino (created when missing).

Option Explicit
Dim shell, files, folder, powershell, workFolder
Set shell = CreateObject("WScript.Shell")
Set files = CreateObject("Scripting.FileSystemObject")
folder = files.GetParentFolderName(WScript.ScriptFullName)
powershell = shell.ExpandEnvironmentStrings("%ProgramFiles%\PowerShell\7\pwsh.exe")
If Not files.FileExists(powershell) Then
    powershell = shell.ExpandEnvironmentStrings("%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe")
End If
workFolder = shell.ExpandEnvironmentStrings("%LOCALAPPDATA%\Klacks.Pennino")
If Not files.FolderExists(workFolder) Then files.CreateFolder workFolder
shell.CurrentDirectory = workFolder
shell.Run """" & powershell & """ -NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -File """ & folder & "\launch-pennino.ps1""", 0, False
