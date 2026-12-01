using MessageBox = System.Windows.MessageBox;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CustomShell.Services;

namespace CustomShell;

public partial class LauncherWindow : Window
{
    private readonly AppCatalogService _catalog;

    public event Action<Models.LaunchableApp>? PinRequested;

    public LauncherWindow(AppCatalogService catalog)
    {
        InitializeComponent();
        _catalog = catalog;
    }

    public async void Present()
    {
        var shouldAnimate = !IsVisible;

        // Show the launcher immediately. Packaged-app enumeration may take a few seconds,
        // so never make the user wait on the catalog before presenting the search surface.
        SearchBox.Clear();
        RefreshResults();
        Show();
        if (shouldAnimate)
            WindowAnimationService.PopIn(this);
        WindowState = WindowState.Normal;
        Activate();
        SearchBox.Focus();
        Keyboard.Focus(SearchBox);

        try
        {
            await _catalog.LoadAsync();
            if (IsVisible)
                RefreshResults();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Application catalog load failed: {ex.Message}");
        }
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Top + (workArea.Height - Height) * 0.28;
        SearchBox.Focus();
        Keyboard.Focus(SearchBox);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => RefreshResults();

    private void RefreshResults()
    {
        var results = _catalog.Search(SearchBox?.Text);
        AppsList.ItemsSource = results;
        CountText.Text = results.Count.ToString();
        _ = LoadIconsAsync(results);
        if (results.Count > 0 && AppsList.SelectedIndex < 0)
            AppsList.SelectedIndex = 0;
        else if (results.Count == 0)
            AppsList.SelectedIndex = -1;
    }

    private async Task LoadIconsAsync(IReadOnlyList<Models.LaunchableApp> apps)
    {
        foreach (var app in apps.Take(18))
        {
            if (app.Icon is not null)
                continue;

            var icon = await Task.Run(() => ShellIconService.GetIcon(string.IsNullOrWhiteSpace(app.IconPath) ? app.ShortcutPath : app.IconPath));
            if (icon is not null)
                app.Icon = icon;
        }

        if (IsLoaded)
            AppsList.Items.Refresh();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Hide();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Enter)
        {
            LaunchSelected();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Down && AppsList.Items.Count > 0)
        {
            AppsList.Focus();
            if (AppsList.SelectedIndex < 0)
                AppsList.SelectedIndex = 0;
            e.Handled = true;
        }
    }

    private void AppsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Selection is intentionally passive; Enter performs the launch.
    }

    private void PinApp_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: Models.LaunchableApp app })
            PinRequested?.Invoke(app);
    }

    private void LaunchSelected()
    {
        if (AppsList.SelectedItem is not Models.LaunchableApp app)
            return;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = app.ShortcutPath,
                Arguments = app.LaunchArguments,
                UseShellExecute = true
            });
            Hide();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Windows couldn't open {app.Name}.\n\n{ex.Message}",
                "Custom Shell", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
