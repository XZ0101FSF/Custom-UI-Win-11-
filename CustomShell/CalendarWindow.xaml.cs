using System.Windows;
using System.Windows.Threading;

namespace CustomShell;

public partial class CalendarWindow : Window
{
    private readonly DispatcherTimer _clock = new();

    public CalendarWindow()
    {
        InitializeComponent();
        CalendarControl.SelectedDate = DateTime.Today;
        _clock.Interval = TimeSpan.FromSeconds(1);
        _clock.Tick += (_, _) => UpdateClock();
    }

    public void Present()
    {
        var show = !IsVisible;
        if (show)
            Show();
        if (show)
            Services.WindowAnimationService.PopIn(this);
        Activate();
        UpdateClock();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Right - Width - 12;
        Top = workArea.Top + 54;
        UpdateClock();
    }

    private void Window_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
        {
            UpdateClock();
            _clock.Start();
        }
        else
        {
            _clock.Stop();
        }
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        ClockText.Text = now.ToString("h:mm:ss tt");
        DateText.Text = now.ToString("dddd, MMMM d, yyyy");
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Hide();

    protected override void OnClosed(EventArgs e)
    {
        _clock.Stop();
        base.OnClosed(e);
    }
}
