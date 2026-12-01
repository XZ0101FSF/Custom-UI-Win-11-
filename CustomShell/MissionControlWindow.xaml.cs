using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using System.Windows;
using System.Windows.Input;
using CustomShell.Models;
using CustomShell.Services;

namespace CustomShell;

public partial class MissionControlWindow : Window
{
    private readonly WindowCatalogService _windows = new();

    public MissionControlWindow()
    {
        InitializeComponent();
    }

    public void Present()
    {
        RefreshWindows();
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
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;
        RefreshWindows();
    }

    private void RefreshWindows()
    {
        var items = _windows.GetVisibleWindows();
        WindowsList.ItemsSource = items;
        WindowCount.Text = $"{items.Count} visible windows";
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshWindows();
    private void Close_Click(object sender, RoutedEventArgs e) => Hide();

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Hide();
            e.Handled = true;
        }
    }

    private void Activate_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: IntPtr handle })
        {
            WindowCatalogService.Activate(handle);
            Hide();
        }
    }
}
