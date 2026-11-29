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
    public bool ShowMediaIsland { get; set; } = true;
    public bool ShowClock { get; set; } = true;
    public double DockScale { get; set; } = 1.0;
    public double TopBarScale { get; set; } = 1.0;
    public double FontScale { get; set; } = 1.0;
    public double DockOpacity { get; set; } = 1.0;
    public double TopBarOpacity { get; set; } = 1.0;
    public DockAlignmentOption DockAlignment { get; set; } = DockAlignmentOption.Center;
    public List<PinnedAppInfo> PinnedApps { get; set; } = PinnedAppInfo.CreateDefaults();
}
