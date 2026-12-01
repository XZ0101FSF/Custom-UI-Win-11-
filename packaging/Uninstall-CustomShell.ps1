[CmdletBinding()]
param(
    [string]$InstallDirectory = (Join-Path $env:LOCALAPPDATA "Programs\CustomShell"),
    [string]$StartMenuDirectory = (Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\Custom Shell"),
    [switch]$RemoveUserSettings,
    [switch]$Force
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($InstallDirectory)) {
    throw "InstallDirectory cannot be empty."
}

$targetDirectory = [System.IO.Path]::GetFullPath($InstallDirectory)
$localPrograms = [System.IO.Path]::GetFullPath((Join-Path $env:LOCALAPPDATA "Programs"))
$localAppData = [System.IO.Path]::GetFullPath($env:LOCALAPPDATA)
$windowsDirectory = [System.IO.Path]::GetFullPath($env:WINDIR)

if ($targetDirectory -eq $localPrograms -or
    $targetDirectory -eq $localAppData -or
    $targetDirectory -eq $windowsDirectory -or
    [System.IO.Path]::GetPathRoot($targetDirectory) -eq $targetDirectory) {
    throw "Refusing to remove a protected or root directory."
}

$installMarker = Join-Path $targetDirectory ".customshell-install"
if (-not (Test-Path -LiteralPath $installMarker -PathType Leaf)) {
    throw "The installation marker is missing. Refusing to remove a folder not created by the Custom Shell installer."
}

if (Get-Process -Name "CustomShell" -ErrorAction SilentlyContinue) {
    throw "Custom Shell is running. Exit it from Control Center before uninstalling."
}

# Remove only this application's optional per-user sign-in entry.
$startupRunKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
if (Test-Path -LiteralPath $startupRunKey) {
    Remove-ItemProperty -LiteralPath $startupRunKey -Name "CustomShell" -ErrorAction SilentlyContinue
}

if (-not $Force) {
    $answer = Read-Host "Remove Custom Shell from this Windows user? (Y/N)"
    if ($answer -notin @("Y", "y", "YES", "yes")) {
        Write-Host "Uninstall cancelled."
        return
    }
}

$shortcutPath = Join-Path $StartMenuDirectory "Custom Shell.lnk"
$uninstallShortcutPath = Join-Path $StartMenuDirectory "Uninstall Custom Shell.lnk"
foreach ($path in @($shortcutPath, $uninstallShortcutPath)) {
    if (Test-Path -LiteralPath $path) {
        Remove-Item -LiteralPath $path -Force
    }
}

if (Test-Path -LiteralPath $StartMenuDirectory -PathType Container) {
    $remaining = @(Get-ChildItem -LiteralPath $StartMenuDirectory -Force)
    if ($remaining.Count -eq 0) {
        Remove-Item -LiteralPath $StartMenuDirectory -Force
    }
}

if (Test-Path -LiteralPath $targetDirectory -PathType Container) {
    Remove-Item -LiteralPath $targetDirectory -Recurse -Force
}

if ($RemoveUserSettings) {
    $settingsDirectory = Join-Path $env:LOCALAPPDATA "CustomShell"
    if (Test-Path -LiteralPath $settingsDirectory -PathType Container) {
        Remove-Item -LiteralPath $settingsDirectory -Recurse -Force
        Write-Host "User settings and diagnostic logs removed."
    }
}
else {
    Write-Host "User settings and diagnostic logs were preserved."
}

Write-Host "Custom Shell has been uninstalled."
Write-Host "The native Windows taskbar and Explorer were not changed."
