using System.Runtime.InteropServices;
using CustomShell.Models;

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

        columns = Math.Clamp(columns, 1, Math.Min(4, windows.Count));
        var area = GetWorkArea(windows[0].Handle);
        var rows = (int)Math.Ceiling(windows.Count / (double)columns);
        var cellWidth = Math.Max(320, (area.Right - area.Left) / columns);
        var cellHeight = Math.Max(240, (area.Bottom - area.Top) / rows);

        for (var index = 0; index < windows.Count; index++)
        {
            var column = index % columns;
            var row = index / columns;
            var remainingWidth = area.Right - (area.Left + column * cellWidth);
            var remainingHeight = area.Bottom - (area.Top + row * cellHeight);
            var width = column == columns - 1 ? remainingWidth : cellWidth;
            var height = row == rows - 1 ? remainingHeight : cellHeight;
            Place(windows[index].Handle, area.Left + column * cellWidth, area.Top + row * cellHeight, width, height);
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
        _ = SetWindowPos(handle, IntPtr.Zero, x, y, Math.Max(240, width), Math.Max(180, height),
            SwpNoZOrder | SwpNoActivate);
    }

    private static Rect GetWorkArea(IntPtr window)
    {
        var monitor = MonitorFromWindow(window, MonitorDefaultToNearest);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info))
            return info.WorkArea;

        return new Rect(0, 0, (int)SystemParametersFallback.Width, (int)SystemParametersFallback.Height);
    }

    // Used only if the monitor API fails; keeps fallback independent from WPF references.
    private static class SystemParametersFallback
    {
        public static double Width => 1280;
        public static double Height => 720;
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
