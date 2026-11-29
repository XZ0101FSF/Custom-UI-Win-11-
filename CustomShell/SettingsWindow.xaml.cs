using System.Windows;
using CustomShell.Models;
using CustomShell.Services;

namespace CustomShell;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
        DockAlignmentCombo.ItemsSource = Enum.GetValues<DockAlignmentOption>();
        LoadValues();
    }

    public void Present()
    {
        LoadValues();
        var show = !IsVisible;
        if (show) Show();
        if (show) WindowAnimationService.PopIn(this);
        Activate();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var area = SystemParameters.WorkArea;
        Left = area.Right - Width - 12;
        Top = area.Top + 54;
    }

    private void LoadValues()
    {
        var s = ShellSettingsService.Current;
        AnimationsCheck.IsChecked = s.AnimationsEnabled;
        RunningAppsCheck.IsChecked = s.ShowRunningApps;
        SystemStatusCheck.IsChecked = s.ShowSystemStatus;
        MediaIslandCheck.IsChecked = s.ShowMediaIsland;
        ClockCheck.IsChecked = s.ShowClock;
        DateCheck.IsChecked = s.ShowDate;
        CpuCheck.IsChecked = s.ShowCpu;
        MemoryCheck.IsChecked = s.ShowMemory;
        BatteryCheck.IsChecked = s.ShowBattery;
        DockLabelsCheck.IsChecked = s.ShowDockLabels;
        RunningLabelsCheck.IsChecked = s.ShowRunningLabels;
        BrandingCheck.IsChecked = s.ShowBranding;
        SearchCheck.IsChecked = s.ShowSearch;
        NotificationsCheck.IsChecked = s.ShowNotificationsButton;
        ControlCenterCheck.IsChecked = s.ShowControlCenterButton;
        AutoHideDockCheck.IsChecked = s.AutoHideDock;
        DockAlignmentCombo.SelectedItem = s.DockAlignment;
        DockScaleSlider.Value = s.DockScale;
        TopBarScaleSlider.Value = s.TopBarScale;
        FontScaleSlider.Value = s.FontScale;
        DockOpacitySlider.Value = s.DockOpacity;
        TopBarOpacitySlider.Value = s.TopBarOpacity;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Hide();

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var current = ShellSettingsService.Current;
        var settings = new ShellSettings
        {
            AnimationsEnabled = AnimationsCheck.IsChecked == true,
            ShowRunningApps = RunningAppsCheck.IsChecked == true,
            ShowSystemStatus = SystemStatusCheck.IsChecked == true,
            ShowMediaIsland = MediaIslandCheck.IsChecked == true,
            ShowClock = ClockCheck.IsChecked == true,
            ShowDate = DateCheck.IsChecked == true,
            ShowCpu = CpuCheck.IsChecked == true,
            ShowMemory = MemoryCheck.IsChecked == true,
            ShowBattery = BatteryCheck.IsChecked == true,
            ShowDockLabels = DockLabelsCheck.IsChecked == true,
            ShowRunningLabels = RunningLabelsCheck.IsChecked == true,
            ShowBranding = BrandingCheck.IsChecked == true,
            ShowSearch = SearchCheck.IsChecked == true,
            ShowNotificationsButton = NotificationsCheck.IsChecked == true,
            ShowControlCenterButton = ControlCenterCheck.IsChecked == true,
            AutoHideDock = AutoHideDockCheck.IsChecked == true,
            DockAlignment = DockAlignmentCombo.SelectedItem is DockAlignmentOption alignment ? alignment : current.DockAlignment,
            DockScale = Math.Clamp(DockScaleSlider.Value, 0.8, 1.3),
            TopBarScale = Math.Clamp(TopBarScaleSlider.Value, 0.8, 1.25),
            FontScale = Math.Clamp(FontScaleSlider.Value, 0.8, 1.4),
            DockOpacity = Math.Clamp(DockOpacitySlider.Value, 0.55, 1.0),
            TopBarOpacity = Math.Clamp(TopBarOpacitySlider.Value, 0.55, 1.0),
            PinnedApps = current.PinnedApps
        };

        try
        {
            ShellSettingsService.Save(settings);
            Hide();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Settings could not be saved.\n\n{ex.Message}",
                "Custom Shell", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}