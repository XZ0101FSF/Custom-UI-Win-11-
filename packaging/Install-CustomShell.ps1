[CmdletBinding()]
param(
    [string]$InstallDirectory = (Join-Path $env:LOCALAPPDATA "Programs\CustomShell"),
    [string]$StartMenuDirectory = (Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\Custom Shell")
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($InstallDirectory)) {
    throw "InstallDirectory cannot be empty."
}

$sourceExe = Join-Path $PSScriptRoot "CustomShell.exe"
$uninstallSource = Join-Path $PSScriptRoot "Uninstall-CustomShell.ps1"

if (-not (Test-Path -LiteralPath $sourceExe -PathType Leaf)) {
    throw "CustomShell.exe was not found beside this installer. Extract the complete release ZIP first."
}

if (-not (Test-Path -LiteralPath $uninstallSource -PathType Leaf)) {
    throw "Uninstall-CustomShell.ps1 was not found beside this installer."
}

$targetDirectory = [System.IO.Path]::GetFullPath($InstallDirectory)
$sourceDirectory = [System.IO.Path]::GetFullPath($PSScriptRoot)

if ($targetDirectory.Equals($sourceDirectory, [StringComparison]::OrdinalIgnoreCase)) {
    throw "InstallDirectory must be different from the extracted release folder."
}

if (Get-Process -Name "CustomShell" -ErrorAction SilentlyContinue) {
    throw "Custom Shell is currently running. Exit it from Control Center, then run the installer again."
}

New-Item -ItemType Directory -Path $targetDirectory -Force | Out-Null

$tempExe = Join-Path $targetDirectory "CustomShell.exe.installing"
$targetExe = Join-Path $targetDirectory "CustomShell.exe"

try {
    Copy-Item -LiteralPath $sourceExe -Destination $tempExe -Force
    Move-Item -LiteralPath $tempExe -Destination $targetExe -Force
    Copy-Item -LiteralPath $uninstallSource -Destination (Join-Path $targetDirectory "Uninstall-CustomShell.ps1") -Force

    New-Item -ItemType Directory -Path $StartMenuDirectory -Force | Out-Null
    $shortcutPath = Join-Path $StartMenuDirectory "Custom Shell.lnk"

    $shell = New-Object -ComObject WScript.Shell
    try {
        $shortcut = $shell.CreateShortcut($shortcutPath)
        $shortcut.TargetPath = $targetExe
        $shortcut.WorkingDirectory = $targetDirectory
        $shortcut.Description = "Custom Shell for Windows"
        $shortcut.IconLocation = "$targetExe,0"
        $shortcut.Save()
    }
    finally {
        if ($null -ne $shortcut) {
            [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($shortcut)
        }
        if ($null -ne $shell) {
            [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($shell)
        }
    }
}
catch {
    if (Test-Path -LiteralPath $tempExe) {
        Remove-Item -LiteralPath $tempExe -Force -ErrorAction SilentlyContinue
    }
    throw
}

Write-Host "Custom Shell installed for the current Windows user."
Write-Host "Start Menu shortcut: $shortcutPath"
Write-Host "Install location: $targetDirectory"
Write-Host "Automatic startup is OFF. The native Windows taskbar and Explorer were not changed."
