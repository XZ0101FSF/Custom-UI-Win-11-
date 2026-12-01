using Point = System.Windows.Point;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Input;
using CustomShell.Services;

namespace CustomShell;

public partial class WindowPreviewWindow : Window
{
    private readonly DwmThumbnailService _thumbnail = new();
    private IntPtr _sourceHandle;

    public event EventHandler? PointerEntered;
    public event EventHandler? PointerLeft;

    public WindowPreviewWindow()
    {
        InitializeComponent();
    }

    public void Present(IntPtr sourceHandle, string title, Point buttonCenter)
    {
        if (sourceHandle == IntPtr.Zero)
            return;

        _sourceHandle = sourceHandle;
        TitleText.Text = string.IsNullOrWhiteSpace(title) ? "Window preview" : title;

        if (!IsVisible)
            Show();

        var area = SystemParameters.WorkArea;
        var left = buttonCenter.X - Width / 2;
        Left = Math.Clamp(left, area.Left + 8, Math.Max(area.Left + 8, area.Right - Width - 8));

        var above = buttonCenter.Y - Height - 12;
        Top = above >= area.Top + 8
            ? above
            : Math.Min(area.Bottom - Height - 8, buttonCenter.Y + 46);

        UpdateLayout();
        AttachThumbnail();
    }

    public void HidePreview()
    {
        _thumbnail.Dispose();
        _sourceHandle = IntPtr.Zero;
        if (IsVisible)
            Hide();
    }

    private void AttachThumbnail()
    {
        var destinationWindow = new WindowInteropHelper(this).Handle;
        if (destinationWindow == IntPtr.Zero || _sourceHandle == IntPtr.Zero)
        {
            FallbackText.Visibility = Visibility.Visible;
            return;
        }

        var origin = PreviewSurface.TranslatePoint(new Point(0, 0), this);
        var dpi = VisualTreeHelper.GetDpi(this);
        var rectangle = new ThumbnailRect(
            (int)Math.Round(origin.X * dpi.DpiScaleX),
            (int)Math.Round(origin.Y * dpi.DpiScaleY),
            (int)Math.Round((origin.X + PreviewSurface.ActualWidth) * dpi.DpiScaleX),
            (int)Math.Round((origin.Y + PreviewSurface.ActualHeight) * dpi.DpiScaleY));

        var attached = _thumbnail.Attach(destinationWindow, _sourceHandle, rectangle);
        FallbackText.Visibility = attached ? Visibility.Collapsed : Visibility.Visible;
    }

    private void PreviewSurface_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var sourceHandle = _sourceHandle;
        HidePreview();
        WindowCatalogService.Activate(sourceHandle);
        e.Handled = true;
    }

    private void Window_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e) =>
        PointerEntered?.Invoke(this, EventArgs.Empty);

    private void Window_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e) =>
        PointerLeft?.Invoke(this, EventArgs.Empty);

    private void Window_Closed(object? sender, EventArgs e)
    {
        _thumbnail.Dispose();
        _sourceHandle = IntPtr.Zero;
    }
}
