# Custom UI for Windows 11

A native, macOS-inspired desktop shell for Windows 11, built with C# and WPF.

## Current milestone

The first milestone is a lightweight, always-on-top dock prototype. It is the foundation for the later menu bar, launcher, control center, and Windows shell integration.

## Requirements

- Windows 11
- .NET 10 SDK
- Visual Studio 2022 with the .NET desktop development workload, or the .NET CLI on Windows

## Build and run

From the repository folder on a Windows machine:

```powershell
dotnet restore
dotnet build
dotnet run
```

> WPF is Windows-only. GitHub Codespaces can edit the source, but a Linux Codespace cannot run or validate this Windows desktop application.

## Safety

The prototype does not terminate Explorer or modify Windows shell settings. Keep the native Windows taskbar available until shell integration is implemented and tested. Any later taskbar-hiding option should be reversible and opt-in.

## Planned components

1. Native dock and taskbar experience
2. Menu bar and system indicators
3. Application launcher
4. Control center
5. Window management and visual effects
6. Settings, themes, and startup integration
