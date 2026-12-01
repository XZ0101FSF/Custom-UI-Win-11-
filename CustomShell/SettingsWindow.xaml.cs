using MessageBox = System.Windows.MessageBox;
using System.Windows;
using System.Windows.Controls;
using CustomShell.Models;
using CustomShell.Services;

namespace CustomShell;

public partial class SettingsWindow : Window
{
    private bool _loading;

    public SettingsWindow()
    {
        InitializeComponent();
        DockAlignmentCombo.ItemsSource = Enum.GetValues<DockAlignmentOption>();
        AccentColorCombo.ItemsSource = new[] { "#9CCBFF", "#7DE2D1", "#C4A7FF", "#FFB86B", "#FF8FA3", "#F4F7FC" };
        LoadValues();
        HookLiveUpdates();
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
        AcrylicBackdropService.Apply(this);
        var area = SystemParameters.WorkArea;
        Height = Math.Min(Height, Math.Max(500, area.Height - 24));
        Width = Math.Min(Width, Math.Max(470, area.Width - 24));
        Left = area.Right - Width - 12;
        Top = Math.Min(area.Top + 54, Math.Max(area.Top, area.Bottom - Height));
    }

    private void LoadValues()
    {
        _loading = true;
        try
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
            AutoHideTopBarCheck.IsChecked = s.AutoHideTopBar;
            LaunchAtStartupCheck.IsChecked = s.LaunchAtStartup;
            TrayIconCheck.IsChecked = s.ShowTrayIcon;
            DockMagnificationCheck.IsChecked = s.ShowDockMagnification;
            DockIconSizeSlider.Value = s.DockIconSize;
            DockCornerRadiusSlider.Value = s.DockCornerRadius;
            DockMagnificationSlider.Value = s.DockMagnificationScale;
            DockSpacingSlider.Value = s.DockItemSpacing;
            AccentColorCombo.SelectedItem = s.AccentColor;
            DockAlignmentCombo.SelectedItem = s.DockAlignment;
            DockScaleSlider.Value = s.DockScale;
            TopBarScaleSlider.Value = s.TopBarScale;
            FontScaleSlider.Value = s.FontScale;
            DockOpacitySlider.Value = s.DockOpacity;
            TopBarOpacitySlider.Value = s.TopBarOpacity;
            UpdateValueLabels();
        }
        finally { _loading = false; }
    }

    private void HookLiveUpdates()
    {
        foreach (var check in new[] { AnimationsCheck, RunningAppsCheck, SystemStatusCheck, MediaIslandCheck,
            ClockCheck, DateCheck, CpuCheck, MemoryCheck, BatteryCheck, DockLabelsCheck, RunningLabelsCheck,
            BrandingCheck, SearchCheck, NotificationsCheck, ControlCenterCheck, AutoHideDockCheck,
            LaunchAtStartupCheck, TrayIconCheck, DockMagnificationCheck, AutoHideTopBarCheck })
        {
            check.Checked += SettingChanged;
            check.Unchecked += SettingChanged;
        }

        foreach (var slider in new[] { DockIconSizeSlider, DockCornerRadiusSlider, DockMagnificationSlider,
            DockSpacingSlider, DockScaleSlider, TopBarScaleSlider, FontScaleSlider, DockOpacitySlider, TopBarOpacitySlider })
            slider.ValueChanged += SliderChanged;

        DockAlignmentCombo.SelectionChanged += SettingChanged;
        AccentColorCombo.SelectionChanged += SettingChanged;
    }

    private void SettingChanged(object sender, RoutedEventArgs e) => ApplyChanges();
    private void SliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        UpdateValueLabels();
        ApplyChanges();
    }

    private void UpdateValueLabels()
    {
        IconSizeValue.Text = Math.Round(DockIconSizeSlider.Value).ToString();
        CornerValue.Text = Math.Round(DockCornerRadiusSlider.Value).ToString();
        MagnificationValue.Text = $"{DockMagnificationSlider.Value:0.00}×";
        SpacingValue.Text = Math.Round(DockSpacingSlider.Value).ToString();
        DockScaleValue.Text = $"{DockScaleSlider.Value:P0}";
        TopScaleValue.Text = $"{TopBarScaleSlider.Value:P0}";
        FontScaleValue.Text = $"{FontScaleSlider.Value:P0}";
        DockOpacityValue.Text = $"{DockOpacitySlider.Value:P0}";
        TopOpacityValue.Text = $"{TopBarOpacitySlider.Value:P0}";
    }

    private void ApplyChanges()
    {
        if (_loading || !IsLoaded) return;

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
            AutoHideTopBar = AutoHideTopBarCheck.IsChecked == true,
            LaunchAtStartup = LaunchAtStartupCheck.IsChecked == true,
            ShowTrayIcon = TrayIconCheck.IsChecked == true,
            ShowDockMagnification = DockMagnificationCheck.IsChecked == true,
            DockIconSize = Math.Clamp(DockIconSizeSlider.Value, 24, 52),
            DockCornerRadius = Math.Clamp(DockCornerRadiusSlider.Value, 10, 36),
            DockMagnificationScale = Math.Clamp(DockMagnificationSlider.Value, 1.05, 1.5),
            DockItemSpacing = Math.Clamp(DockSpacingSlider.Value, 0, 12),
            AccentColor = AccentColorCombo.SelectedItem as string ?? "#9CCBFF",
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
            if (settings.LaunchAtStartup != current.LaunchAtStartup)
                StartupRegistrationService.SetEnabled(settings.LaunchAtStartup);
            ShellSettingsService.Save(settings);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not apply this setting.\n\n{ex.Message}",
                "Custom Shell", MessageBoxButton.OK, MessageBoxImage.Warning);
            LoadValues();
        }
    }

    private void Header_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ButtonState == System.Windows.Input.MouseButtonState.Pressed)
            DragMove();
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Escape)
        {
            Hide();
            e.Handled = true;
        }
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        var defaults = new ShellSettings();
        try
        {
            if (ShellSettingsService.Current.LaunchAtStartup)
                StartupRegistrationService.SetEnabled(false);

            ShellSettingsService.Save(defaults);
            LoadValues();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not reset preferences.\\n\\n{ex.Message}",
                "Custom Shell", MessageBoxButton.OK, MessageBoxImage.Warning);
            LoadValues();
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Hide();
}