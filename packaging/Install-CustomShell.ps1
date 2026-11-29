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
$targetRoot = $targetDirectory.TrimEnd([System.IO.Path]::DirectorySeparatorChar) + [System.IO.Path]::DirectorySeparatorChar
$sourceRoot = $sourceDirectory.TrimEnd([System.IO.Path]::DirectorySeparatorChar) + [System.IO.Path]::DirectorySeparatorChar

if ($targetDirectory.Equals($sourceDirectory, [StringComparison]::OrdinalIgnoreCase) -or
    $targetRoot.StartsWith($sourceRoot, [StringComparison]::OrdinalIgnoreCase) -or
    $sourceRoot.StartsWith($targetRoot, [StringComparison]::OrdinalIgnoreCase)) {
    throw "InstallDirectory must be separate from the extracted release folder."
}

$installMarker = Join-Path $targetDirectory ".customshell-install"
if (Test-Path -LiteralPath $targetDirectory -PathType Container) {
    $existingItems = @(Get-ChildItem -LiteralPath $targetDirectory -Force)
    if ($existingItems.Count -gt 0 -and -not (Test-Path -LiteralPath $installMarker -PathType Leaf)) {
        throw "InstallDirectory already contains files and is not a Custom Shell installation. Choose another folder."
    }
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
    Set-Content -LiteralPath $installMarker -Value "Custom Shell installation marker" -Encoding utf8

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
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($shortcut)
        $shortcut = $null

        $uninstallShortcutPath = Join-Path $StartMenuDirectory "Uninstall Custom Shell.lnk"
        $uninstallShortcut = $shell.CreateShortcut($uninstallShortcutPath)
        $uninstallShortcut.TargetPath = Join-Path $env:SystemRoot "System32\WindowsPowerShell\v1.0\powershell.exe"
        $uninstallScriptPath = Join-Path $targetDirectory "Uninstall-CustomShell.ps1"
        $uninstallShortcut.Arguments = '-NoLogo -NoProfile -ExecutionPolicy Bypass -File "' + $uninstallScriptPath + '"'
        $uninstallShortcut.WorkingDirectory = $targetDirectory
        $uninstallShortcut.Description = "Uninstall Custom Shell"
        $uninstallShortcut.Save()
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($uninstallShortcut)
        $uninstallShortcut = $null
    }
    finally {
        if ($null -ne $shortcut) {
            [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($shortcut)
        }
        if ($null -ne $uninstallShortcut) {
            [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($uninstallShortcut)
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
