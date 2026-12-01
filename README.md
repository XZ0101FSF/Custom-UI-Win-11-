# Custom Shell for Windows 11

A native, productivity-focused Windows desktop shell inspired by Seelen UI and selected macOS interactions. Built with C# and WPF on .NET 10; it does not embed Chromium or Electron.

> **Development preview:** this is an active build, not a production taskbar replacement. The normal Windows taskbar and Explorer stay enabled.

## Current feature set

- **Dock:** pinned shortcuts, drag-and-drop ordering, move-left/move-right context controls, live running-window items, native application icons, and activation/minimize/close actions.
- **Window previews:** hover a running app for a DWM live thumbnail; click the preview to focus that window.
- **Application launcher:** cached Start Menu shortcuts plus Windows packaged-app discovery via `Get-StartApps` (3.5-second timeout and classic-shortcut fallback), fuzzy search, keyboard selection, launching, pinning, and asynchronous icon loading.
- **Top bar:** clock, date, system memory load, battery status, launcher and preferences access.
- **Media island:** live track/artist text in the top bar, event-driven playback-state updates, quick play/pause, and a full popup with previous/next controls for compatible Windows media sessions.
- **Calendar:** clock and monthly calendar flyout.
- **Control Center:** Windows settings entry points, exact monitor-work-area tiling/snap actions, virtual desktop shortcuts, clipboard history, widgets, notifications, and quick settings.
- **Mission Control:** overview of visible application windows with one-click activation.
- **System Monitor:** live CPU, memory, disk, network, and battery data with 15-minute CPU/RAM sparklines sampled every 3 seconds; refreshes only while open.
- **Preferences:** live, auto-saved controls for interface animations, top-bar and dock visibility, independent top-bar/dock auto-hide, dock magnification, icon sizing, spacing, corner radius, opacity, scale, font scale, accent color, left/center/right dock alignment, optional sign-in startup, and a notification-area menu. Auto-hide, startup, and tray options are off by default.
- **Motion:** short, event-driven entrance animations; no continuous decorative animation loop.

Some actions open the corresponding native Windows experience. These controls do not bypass Windows permission prompts or attempt unsupported system-level toggles.

## Keyboard shortcuts

| Shortcut | Action |
|---|---|
| Ctrl + Alt + Space | Open application launcher |
| Ctrl + Alt + M | Toggle media panel |
| Ctrl + Alt + C | Toggle Control Center |
| Ctrl + Alt + W | Open Mission Control |

Windows-native shortcuts exposed in Control Center include Win + A (Quick Settings), Win + N (Notifications), Win + V (Clipboard history), Win + W (Widgets), and Win + Tab (Task View).

## Requirements

- Windows 11 x64
- .NET 10 SDK to build from source
- The published Windows x64 portable build bundles its .NET runtime and does not require a separate .NET Desktop Runtime installation

## Build and run

From the repository root in PowerShell or Command Prompt:

    dotnet restore CustomShell/CustomShell.csproj
    dotnet build CustomShell/CustomShell.csproj --configuration Release
    dotnet run --project CustomShell/CustomShell.csproj

Run the unit tests:

    dotnet test CustomShell.Tests/CustomShell.Tests.csproj --configuration Release

The Windows GitHub Actions workflow publishes a self-contained Windows x64 portable artifact on main pushes and pull requests. The executable bundles the .NET runtime; the artifact is a ZIP and can be extracted without installing a separate runtime.

> WPF is Windows-only. GitHub Codespaces can edit the source, but Linux Codespaces cannot run or validate this Windows desktop application.

## Local preferences

Preferences are saved under the Local Application Data folder in CustomShell/settings.json.

The app does not auto-start with Windows or hide/replace the native Windows taskbar. The dock can optionally auto-hide behind a thin reveal strip just above the taskbar, and the top bar has a separate auto-hide setting; both are OFF by default. Pin ordering, appearance, visibility, and auto-hide preferences are saved locally.

## Install and uninstall

The release package includes a double-click installer and a PowerShell installer. Extract the complete ZIP, then run `Install-CustomShell.cmd` (or run `Install-CustomShell.ps1` from PowerShell with a process-scoped execution-policy bypass).

The installer copies the self-contained executable into your current user's Programs folder and creates Start Menu entries for Custom Shell and its uninstaller. It does not require administrator rights, add an auto-start entry, or replace the Windows taskbar.

To remove it, use **Start Menu → Uninstall Custom Shell**. Close Custom Shell first. User preferences and diagnostic logs are preserved by default. To delete them too, run the installed uninstaller with `-RemoveUserSettings` from PowerShell.

## Safety and remaining work

Explorer and the native taskbar remain available as recovery paths. Do not replace or hide the native taskbar during this development stage.

Still required before a daily-use release: packaged-app icon polish, richer widgets and historical system metrics, theming/layout customization, full multi-monitor and DPI handling, AppBar/taskbar integration with rollback, an updater, and real-hardware performance and recovery testing.

A successful CI build is not proof of runtime stability. Hardware-specific testing is still required on the target Windows laptop.
