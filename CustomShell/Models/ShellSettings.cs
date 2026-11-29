using CustomShell.Models;

namespace CustomShell.Models;

public enum DockAlignmentOption
{
    Left,
    Center,
    Right
}

public sealed class ShellSettings
{
    public bool AnimationsEnabled { get; set; } = true;
    public bool ShowRunningApps { get; set; } = true;
    public bool ShowSystemStatus { get; set; } = true;
    public bool AutoHideDock { get; set; }
    public DockAlignmentOption DockAlignment { get; set; } = DockAlignmentOption.Center;
    public List<PinnedAppInfo> PinnedApps { get; set; } = PinnedAppInfo.CreateDefaults();
}
