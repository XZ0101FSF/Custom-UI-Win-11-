using CustomShell.Models;

namespace CustomShell.Models;

public sealed class ShellSettings
{
    public bool AnimationsEnabled { get; set; } = true;
    public bool ShowRunningApps { get; set; } = true;
    public bool ShowSystemStatus { get; set; } = true;
    public List<PinnedAppInfo> PinnedApps { get; set; } = PinnedAppInfo.CreateDefaults();
}
