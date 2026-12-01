using Color = System.Windows.Media.Color;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CustomShell;

/// <summary>
/// A thin hit-testable reveal strip just above the native Windows taskbar.
/// It never covers or modifies the taskbar itself.
/// </summary>
public sealed class DockRevealWindow : Window
{
    public event EventHandler? RevealRequested;

    public DockRevealWindow()
    {
        Width = 800;
        Height = 5;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = new SolidColorBrush(Color.FromArgb(1, 255, 255, 255));
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        Topmost = true;
        Content = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(2, 220, 235, 255)),
            CornerRadius = new CornerRadius(3)
        };
        MouseEnter += (_, _) => RevealRequested?.Invoke(this, EventArgs.Empty);
        PositionStrip();
    }

    public void PositionStrip()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left;
        Top = area.Bottom - Height;
        Width = Math.Max(1, area.Width);
    }
}
