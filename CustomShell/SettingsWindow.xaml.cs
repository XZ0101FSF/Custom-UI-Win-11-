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
        if (show)
            Show();
        if (show)
            WindowAnimationService.PopIn(this);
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
        var settings = ShellSettingsService.Current;
        AnimationsCheck.IsChecked = settings.AnimationsEnabled;
        RunningAppsCheck.IsChecked = settings.ShowRunningApps;
        SystemStatusCheck.IsChecked = settings.ShowSystemStatus;
        AutoHideDockCheck.IsChecked = settings.AutoHideDock;
        DockAlignmentCombo.SelectedItem = settings.DockAlignment;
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
            AutoHideDock = AutoHideDockCheck.IsChecked == true,
            DockAlignment = DockAlignmentCombo.SelectedItem is DockAlignmentOption alignment
                ? alignment
                : current.DockAlignment,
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
