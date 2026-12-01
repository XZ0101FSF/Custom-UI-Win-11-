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
    public bool AutoHideTopBar { get; set; }
    public bool ShowMediaIsland { get; set; } = true;
    public bool ShowClock { get; set; } = true;
    public bool ShowDate { get; set; } = true;
    public bool ShowCpu { get; set; } = true;
    public bool ShowMemory { get; set; } = true;
    public bool ShowBattery { get; set; } = true;
    public bool ShowDockLabels { get; set; } = true;
    public bool ShowRunningLabels { get; set; } = true;
    public bool ShowBranding { get; set; } = true;
    public bool ShowSearch { get; set; } = true;
    public bool ShowNotificationsButton { get; set; } = true;
    public bool ShowControlCenterButton { get; set; } = true;
    public bool LaunchAtStartup { get; set; }
    public bool ShowTrayIcon { get; set; }
    public bool ShowDockMagnification { get; set; } = true;
    public double DockIconSize { get; set; } = 36;
    public double DockCornerRadius { get; set; } = 26;
    public double DockMagnificationScale { get; set; } = 1.18;
    public double DockItemSpacing { get; set; } = 5;
    public string AccentColor { get; set; } = "#9CCBFF";
    public double DockScale { get; set; } = 1.0;
    public double TopBarScale { get; set; } = 1.0;
    public double FontScale { get; set; } = 1.0;
    public double DockOpacity { get; set; } = 1.0;
    public double TopBarOpacity { get; set; } = 1.0;
    public DockAlignmentOption DockAlignment { get; set; } = DockAlignmentOption.Center;
    public List<PinnedAppInfo> PinnedApps { get; set; } = PinnedAppInfo.CreateDefaults();

    /// <summary>Repairs invalid or out-of-range values before settings reach WPF controls.</summary>
    public ShellSettings Normalize()
    {
        static double ClampFinite(double value, double fallback, double min, double max) =>
            double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;

        DockIconSize = ClampFinite(DockIconSize, 36, 24, 52);
        DockCornerRadius = ClampFinite(DockCornerRadius, 26, 10, 36);
        DockMagnificationScale = ClampFinite(DockMagnificationScale, 1.18, 1.05, 1.5);
        DockItemSpacing = ClampFinite(DockItemSpacing, 5, 0, 12);
        DockScale = ClampFinite(DockScale, 1, 0.8, 1.3);
        TopBarScale = ClampFinite(TopBarScale, 1, 0.8, 1.25);
        FontScale = ClampFinite(FontScale, 1, 0.8, 1.4);
        DockOpacity = ClampFinite(DockOpacity, 1, 0.55, 1);
        TopBarOpacity = ClampFinite(TopBarOpacity, 1, 0.55, 1);

        if (!Enum.IsDefined(typeof(DockAlignmentOption), DockAlignment))
            DockAlignment = DockAlignmentOption.Center;

        if (string.IsNullOrWhiteSpace(AccentColor) ||
            !System.Text.RegularExpressions.Regex.IsMatch(AccentColor, "^#[0-9A-Fa-f]{6}([0-9A-Fa-f]{2})?$"))
            AccentColor = "#9CCBFF";

        PinnedApps = PinnedApps?.Where(app => app is not null).ToList()
            ?? PinnedAppInfo.CreateDefaults();

        return this;
    }
}
