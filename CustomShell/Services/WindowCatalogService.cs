using System.Diagnostics;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using CustomShell.Models;

namespace CustomShell.Services;

/// <summary>Enumerates top-level user windows and provides safe activation.</summary>
public sealed class WindowCatalogService
{
    private const uint GwOwner = 4;
    private const int SwRestore = 9;
    private static readonly uint CurrentProcessId = (uint)Environment.ProcessId;

    public IReadOnlyList<DesktopWindow> GetVisibleWindows()
    {
        var windows = new List<DesktopWindow>();

        EnumWindows((handle, lParam) =>
        {
            if (!IsWindowVisible(handle) || GetWindow(handle, GwOwner) != IntPtr.Zero)
                return true;

            var titleLength = GetWindowTextLength(handle);
            if (titleLength <= 0)
                return true;

            var titleBuffer = new StringBuilder(titleLength + 1);
            _ = GetWindowText(handle, titleBuffer, titleBuffer.Capacity);
            var title = titleBuffer.ToString().Trim();
            if (title.Length == 0)
                return true;

            _ = GetWindowThreadProcessId(handle, out var processId);
            if (processId == CurrentProcessId)
                return true;

            string processName;
            var executablePath = string.Empty;
            try
            {
                using var process = Process.GetProcessById((int)processId);
                processName = process.ProcessName;
                try
                {
                    executablePath = process.MainModule?.FileName ?? string.Empty;
                }
                catch (Win32Exception)
                {
                    // Protected/system processes may not expose their executable path.
                }
                catch (InvalidOperationException)
                {
                    // The process may exit while its window is being enumerated.
                }
            }
            catch (ArgumentException)
            {
                return true;
            }
            catch (InvalidOperationException)
            {
                return true;
            }
            catch (Win32Exception)
            {
                return true;
            }

            windows.Add(new DesktopWindow(handle, title, processName, executablePath));
            return true;
        }, IntPtr.Zero);

        // EnumWindows returns top-level windows in z-order; retain that order so
        // snap actions target the foremost non-shell app window first.
        return windows;
    }

    public static void Activate(IntPtr handle)
    {
        if (handle == IntPtr.Zero || !IsWindow(handle))
            return;

        if (IsIconic(handle))
            _ = ShowWindow(handle, SwRestore);

        _ = SetForegroundWindow(handle);
    }

    private delegate bool EnumWindowsProc(IntPtr handle, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr handle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindow(IntPtr handle);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr handle, uint command);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetWindowText(IntPtr handle, StringBuilder text, int maxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetWindowTextLength(IntPtr handle);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr handle, out uint processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr handle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr handle, int command);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr handle);
}
