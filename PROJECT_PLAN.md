# Custom Shell for Windows 11 — Product Plan

## Product goal
Build a lightweight, native Windows desktop shell inspired by Seelen UI's productivity features and selected macOS interactions. The objective is a practical desktop environment, not merely a visual theme.

## Design principles
- Native Windows UI; no Electron or browser-rendered shell.
- No unmeasured performance promises. Profile idle CPU, private bytes, responsiveness, and battery use.
- Keyboard-first interactions with mouse support.
- Modular features and locally stored preferences.
- Preserve Windows Explorer and provide a known-good recovery path.
- Do not hide or replace the native taskbar until AppBar integration, crash recovery, and rollback have passed hardware testing.

## Current implementation status

### Implemented in the development branch
- Floating translucent dock with pinned shortcuts, drag-and-drop reordering, context-menu move controls, and unpin.
- Hover live-window previews using the Windows DWM thumbnail API; click a preview to activate its source window.
- Live visible-window enumeration, native icon loading, activation, minimize, and normal WM_CLOSE requests.
- Cached Start Menu and Windows packaged-app launcher (`Get-StartApps`) with fuzzy search, keyboard selection, pinning, and Ctrl+Alt+Space; packaged-app discovery has a bounded 3.5-second timeout and falls back to classic shortcuts.
- Top bar with clock, date, memory load, battery status, media button, preferences, and navigation.
- Top-bar media island with event-driven title/artist and playback state; quick play/pause plus full popup using the shared Windows global media-session manager.
- Calendar and clock flyout.
- Control Center with Windows settings entry points, exact monitor-work-area tiling/snap actions, virtual desktop shortcuts, clipboard history, widgets, notifications, and Quick Settings.
- Mission Control-style list of visible windows, plus native Task View shortcut.
- System Monitor with live CPU, memory, disk, network, and battery readings, plus bounded 15-minute CPU/RAM history charts (sampled every 3 seconds while the panel is open).
- Live auto-saved preferences for animations, independent top-bar/dock auto-hide, visibility, magnification, sizing, spacing, opacity, scale, accent color, startup, and tray controls; settings are normalized against safe bounds before persistence or UI use.
- Lazy creation of the launcher and panels; the launcher surface appears immediately while the first Start Menu and packaged-app catalog scan runs asynchronously.
- Native WinEvent hooks for running-window changes, with a slow reconciliation scan and polling fallback.
- Per-user installer/uninstaller scripts that preserve settings by default and do not enable auto-start.
- Safe quit action; normal Explorer and Windows taskbar remain enabled.
- Automated Windows CI for tests, Release build, and win-x64 publishing.

### Still incomplete
- Richer packaged-app icon extraction and discovery fallback for systems where the Windows `Get-StartApps` command is unavailable.
- Custom workspace enumeration and per-app workspace rules.
- Native notification aggregation, custom quick-setting toggles, and richer widget cards.
- Longer-term network/disk history and battery trends; CPU/RAM now retain up to 15 minutes of in-memory samples while the System Monitor is open.
- Broader theme presets, density controls, and more positioning options.
- Full multi-monitor support, mixed-DPI placement, and display-change recovery (window tiling uses the nearest monitor's work area).
- Reversible AppBar integration and safe taskbar takeover.
- Updater.
- Real-hardware performance profiling and reliability verification.

## Roadmap

### Phase 1 — Core shell
Current dock, launcher, top bar, live previews, pin management, window actions, saved dock alignment, optional dock auto-hide, and per-user install/uninstall scripts are implemented. Next: improve packaged-app icon extraction, display-change recovery, and shell lifecycle reliability.

### Phase 2 — Productivity
Improve fuzzy application/action search, keyboard shortcut customization, clipboard workflows, and searchable settings/actions.

### Phase 3 — Multitasking
Extend the existing DWM previews and visible-window management with workspace awareness, tiling refinements, and keyboard-driven window movement.

### Phase 4 — Widgets and interface polish
Add compact system widgets, themes, media artwork, notification integrations, and refined motion.

### Phase 5 — Reliability and release
Test multi-monitor/DPI, sleep/wake, lock/unlock, Explorer restart, crash recovery, and uninstall rollback. Profile on the target 8 GB Windows laptop before enabling startup or taskbar takeover.

## Technical direction
Keep C# and WPF targeting net10.0-windows10.0.19041.0. Isolate Windows API calls in small services. Avoid background polling where event notifications are available; keep periodic refresh intervals low-frequency and limited to visible panels.

## Development and testing
GitHub is the source of truth. Windows GitHub Actions runs automated tests, a Release build, and a win-x64 publish. WPF must still be exercised on the actual Windows laptop for rendering, shell integration, performance, DPI, sleep/wake, and recovery behavior.
