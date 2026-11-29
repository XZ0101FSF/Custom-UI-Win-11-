using System.Runtime.InteropServices;
using CustomShell.Models;
using System.Windows;

namespace CustomShell.Services;

/// <summary>Applies native window layouts without injecting into the target applications.</summary>
public sealed class WindowLayoutService
{
    private const uint MonitorDefaultToNearest = 2;
    private const int SwRestore = 9;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;

    public void TileColumns(IReadOnlyList<DesktopWindow> windows, int columns)
    {
        if (windows.Count == 0)
            return;

        var area = GetWorkArea(windows[0].Handle);
        var tiles = WindowTileCalculator.Calculate(
            area.Left, area.Top, area.Right - area.Left, area.Bottom - area.Top,
            windows.Count, columns);

        for (var index = 0; index < windows.Count; index++)
        {
            var tile = tiles[index];
            Place(windows[index].Handle, tile.X, tile.Y, tile.Width, tile.Height);
        }
    }

    public void SnapFirstLeft(IReadOnlyList<DesktopWindow> windows) => SnapFirst(windows, left: true);
    public void SnapFirstRight(IReadOnlyList<DesktopWindow> windows) => SnapFirst(windows, left: false);

    private static void SnapFirst(IReadOnlyList<DesktopWindow> windows, bool left)
    {
        if (windows.Count == 0)
            return;

        var area = GetWorkArea(windows[0].Handle);
        var width = (area.Right - area.Left) / 2;
        Place(windows[0].Handle, left ? area.Left : area.Left + width, area.Top,
            left ? width : area.Right - area.Left - width, area.Bottom - area.Top);
    }

    private static void Place(IntPtr handle, int x, int y, int width, int height)
    {
        if (handle == IntPtr.Zero || !IsWindow(handle))
            return;

        _ = ShowWindow(handle, SwRestore);
        _ = SetWindowPos(handle, IntPtr.Zero, x, y, Math.Max(1, width), Math.Max(1, height),
            SwpNoZOrder | SwpNoActivate);
    }

    private static Rect GetWorkArea(IntPtr window)
    {
        var monitor = MonitorFromWindow(window, MonitorDefaultToNearest);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info))
            return info.WorkArea;

        var fallback = SystemParameters.WorkArea;
        return new Rect((int)fallback.Left, (int)fallback.Top, (int)fallback.Right, (int)fallback.Bottom);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public Rect(int left, int top, int right, int bottom)
        {
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect MonitorArea;
        public Rect WorkArea;
        public uint Flags;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindow(IntPtr handle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr handle, int command);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr handle, IntPtr insertAfter, int x, int y,
        int width, int height, uint flags);
}
