using System.Windows;
using System.Windows.Threading;
using CustomShell.Services;

namespace CustomShell;

public partial class SystemMetricsWindow : Window
{
    private readonly SystemStatusService _status = new();
    private readonly DispatcherTimer _timer = new();
    private bool _refreshing;

    public SystemMetricsWindow()
    {
        InitializeComponent();
        _timer.Interval = TimeSpan.FromSeconds(3);
        _timer.Tick += async (_, _) => await RefreshMetricsAsync();
    }

    public void Present()
    {
        var show = !IsVisible;
        if (show)
            Show();
        if (show)
            WindowAnimationService.PopIn(this);
        Activate();
        _ = RefreshMetricsAsync();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var area = SystemParameters.WorkArea;
        Left = area.Right - Width - 12;
        Top = area.Top + 54;
    }

    private void Window_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
        {
            _timer.Start();
            _ = RefreshMetricsAsync();
        }
        else
        {
            _timer.Stop();
        }
    }

    private void Window_Closed(object? sender, EventArgs e) => _timer.Stop();
    private void Close_Click(object sender, RoutedEventArgs e) => Hide();

    private async Task RefreshMetricsAsync()
    {
        if (_refreshing || !IsVisible)
            return;

        _refreshing = true;
        try
        {
            var snapshot = await Task.Run(() => new
            {
                Cpu = _status.GetCpuUsagePercent(),
                Memory = _status.GetMemoryLoadPercent(),
                Disk = _status.GetSystemDriveUsage(),
                Network = _status.GetNetworkRates(),
                Battery = _status.GetBattery()
            });

            CpuValue.Text = snapshot.Cpu is int cpu ? $"{cpu}%" : "Sampling...";
            MemoryValue.Text = snapshot.Memory is int memory ? $"{memory}%" : "Unavailable";

            if (snapshot.Disk is { } disk)
            {
                var freeGb = disk.FreeBytes / 1024d / 1024d / 1024d;
                var totalGb = disk.TotalBytes / 1024d / 1024d / 1024d;
                DiskValue.Text = $"{disk.FreePercent}% free";
                DiskDetail.Text = $"{freeGb:F1} / {totalGb:F1} GB";
            }
            else
            {
                DiskValue.Text = "Unavailable";
                DiskDetail.Text = "System drive";
            }

            if (snapshot.Network is { } network)
                NetworkValue.Text = $"↓ {network.DownloadKiBps:F0}  ↑ {network.UploadKiBps:F0}";
            else
                NetworkValue.Text = "Sampling...";

            BatteryValue.Text = snapshot.Battery.BatteryPercent is int percent
                ? $"{percent}%{(snapshot.Battery.OnAcPower ? " · AC" : string.Empty)}"
                : snapshot.Battery.OnAcPower ? "On AC power" : "Unavailable";
        }
        catch (Exception ex)
        {
            CpuValue.Text = MemoryValue.Text = DiskValue.Text = NetworkValue.Text = "Unavailable";
            BatteryValue.Text = ex.GetType().Name;
        }
        finally
        {
            _refreshing = false;
        }
    }
}
