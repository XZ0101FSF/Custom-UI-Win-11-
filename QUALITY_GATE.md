# Quality and Release Gate

This checklist is mandatory before calling any build ready for daily use.

## Automated gates
- [x] Current development-branch Windows x64 Release build succeeds on a clean GitHub Actions runner.
- [x] Current development-branch unit tests pass (16 tests).
- [x] Publish completes and produces a downloadable artifact.
- [x] No compiler warnings or errors in the latest verified Release build.
- [ ] Static checks and dependency review pass.
- [x] Package output and required .NET Desktop Runtime are documented.

## Runtime gates on real Windows hardware
- [ ] Cold start, repeated start, clean exit, and restart.
- [ ] Explorer restart and recovery behavior.
- [ ] Native taskbar remains recoverable; no permanent shell replacement during beta.
- [ ] Multi-monitor, mixed DPI, display rotation, resolution change.
- [ ] Sleep/resume, lock/unlock, user sign-out/sign-in.
- [ ] App launch, activation, minimize/restore, close, and preview behavior.
- [ ] Keyboard navigation, focus order, shortcut conflicts, and accessibility labels.
- [ ] Media session changes, play/pause, track changes, missing sessions, and incompatible players.
- [ ] Calendar, settings, clipboard, widgets, and notification shortcuts work without stealing focus unexpectedly.
- [ ] Animation remains smooth under CPU and memory pressure.
- [ ] No runaway polling, timers, event subscriptions, or background processes.
- [ ] Settings persist, reset, and recover from malformed configuration.
- [ ] Uninstall/disable procedure restores the normal Windows desktop.

## Performance measurements
Measure on the target laptop after startup and after 15 minutes idle:
- Private working set and total process memory
- Idle CPU and CPU during launcher, media, and window animations
- Startup time
- UI responsiveness while launching apps and switching windows
- Battery impact where measurable

Record the Windows version, display configuration, power mode, and test conditions. Compare against the same machine with the custom shell closed and with the original Windows taskbar enabled.

## Release policy
A successful CI build is not proof of runtime stability. Do not hide or replace the Windows taskbar, enable automatic startup by default, or label the app production-ready until the real-hardware gates above have been completed. Any failed critical gate blocks release.
