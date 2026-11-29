# Custom UI for Windows 11 — Product Plan

## Product goal
Create a lightweight, native Windows desktop shell inspired by Seelen UI's productivity features and selected macOS interactions. This is not just a visual theme or dock.

## Design principles
- Windows-native implementation; avoid Electron and browser-based desktop rendering.
- Keep idle CPU and memory use low; measure actual usage before making performance claims.
- Keyboard-first interactions with mouse support.
- Modular features that can be enabled or disabled independently.
- Preserve Windows Explorer and provide safe recovery paths.
- Never hide or replace the native taskbar by default until the custom shell is stable and tested.

## Feature roadmap

### Phase 1 — Core shell
- Custom bottom dock / taskbar surface
- Pinned and running application support
- App activation and window previews
- Top menu bar with clock, system tray and status indicators
- Theme and layout settings
- Startup behavior with a safe exit/recovery mechanism

### Phase 2 — Productivity
- Spotlight-style launcher with fuzzy app search
- Search installed apps and common Windows settings
- Keyboard shortcut system
- Clipboard history integration (using Windows capabilities)
- Quick actions and searchable commands

### Phase 3 — Multitasking
- Window snapping and tiling layouts
- Keyboard-driven focus and window movement
- Virtual desktop/workspace switcher
- Mission Control-style overview
- Per-application workspace rules

### Phase 4 — Widgets and macOS-inspired features
- Calendar and clock
- Media controls
- CPU, memory, network and battery widgets
- Notification center and Do Not Disturb control
- Quick settings flyouts
- Liquid Glass-inspired visual effects

### Phase 5 — Reliability and release
- Multi-monitor and DPI testing
- Startup, sleep/wake and display-change testing
- Performance profiling on an 8 GB Windows laptop
- Settings backup/reset
- Installer and reversible taskbar integration

## Technical direction
The current prototype uses C# and WPF targeting `net10.0-windows`. Keep the first milestone native and simple. Use Windows APIs only behind small service classes. Reassess UI technology only if measured performance or required Windows integration makes it necessary.

## Development and testing
GitHub Codespaces is for editing and source management. WPF must be built and tested on Windows. The native Windows taskbar must remain available during early development.
