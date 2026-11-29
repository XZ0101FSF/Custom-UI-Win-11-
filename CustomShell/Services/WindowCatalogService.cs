using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using CustomShell.Models;

namespace CustomShell.Services;

/// <summary>Enumerates top-level user windows and provides safe activation.</summary>
public sealed class WindowCatalogService
{
    private const uint GwOwner = 4;
    private const int SwRestore = 9;
    private const int SwMinimize = 6;
    private const uint WmClose = 0x0010;
    private static readonly uint CurrentProcessId = (uint)Environment.ProcessId;
    private readonly Dictionary<uint, ProcessMetadata> _processCache = new();

    private sealed record ProcessMetadata(string Name, string ExecutablePath);
    private static readonly HashSet<string> ShellWindowClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd"
    };

    public IReadOnlyList<DesktopWindow> GetVisibleWindows()
    {
        var windows = new List<DesktopWindow>();
        var observedProcessIds = new HashSet<uint>();
        EnumWindowsProc callback = (handle, lParam) =>
        {
            // Exceptions must never escape a managed callback invoked by user32.
            // An exception crossing this unmanaged boundary can terminate the process.
            try
            {
                if (!IsWindowVisible(handle) || GetWindow(handle, GwOwner) != IntPtr.Zero)
                    return true;

                var classBuffer = new StringBuilder(128);
                _ = GetClassName(handle, classBuffer, classBuffer.Capacity);
                if (ShellWindowClasses.Contains(classBuffer.ToString()))
                    return true;

                var titleLength = GetWindowTextLength(handle);
                if (titleLength <= 0)
                    return true;

                var titleBuffer = new StringBuilder(Math.Min(titleLength + 1, 4096));
                _ = GetWindowText(handle, titleBuffer, titleBuffer.Capacity);
                var title = titleBuffer.ToString().Trim();
                if (title.Length == 0)
                    return true;

                _ = GetWindowThreadProcessId(handle, out var processId);
                if (processId == 0 || processId == CurrentProcessId)
                    return true;

                observedProcessIds.Add(processId);
                if (!_processCache.TryGetValue(processId, out var metadata))
                {
                    try
                    {
                        using var process = Process.GetProcessById((int)processId);
                        var processName = process.ProcessName;
                        var executablePath = string.Empty;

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
                        catch (NotSupportedException)
                        {
                            // Some process implementations do not expose a main module.
                        }

                        metadata = new ProcessMetadata(processName, executablePath);
                        _processCache[processId] = metadata;
                    }
                    catch (ArgumentException)
                    {
                        // The process may exit between window enumeration and process lookup.
                        return true;
                    }
                    catch (InvalidOperationException)
                    {
                        // The process may be terminating.
                        return true;
                    }
                    catch (Win32Exception)
                    {
                        // Access to a protected/system process may be denied.
                        return true;
                    }
                }

                windows.Add(new DesktopWindow(handle, title, metadata.Name, metadata.ExecutablePath));

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Skipping an inaccessible desktop window: {ex.Message}");
                return true;
            }
        };

        try
        {
            _ = EnumWindows(callback, IntPtr.Zero);
        }
        catch (Exception ex)
        {
            ShellDiagnostics.Write("WindowCatalog: enumeration threw", ex);
            Debug.WriteLine($"Windows enumeration failed: {ex.Message}");
        }

        // Forget processes that disappeared from the visible-window snapshot. This
        // bounds cache growth and ensures a reused PID is resolved again on next sighting.
        foreach (var processId in _processCache.Keys.Where(pid => !observedProcessIds.Contains(pid)).ToArray())
            _processCache.Remove(processId);

        // EnumWindows returns top-level windows in z-order; retain that order so
        // snap actions target the foremost eligible application window first.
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

    public static bool Minimize(IntPtr handle)
    {
        if (handle == IntPtr.Zero || !IsWindow(handle))
            return false;

        _ = ShowWindow(handle, SwMinimize);
        return true;
    }

    /// <summary>Posts a normal WM_CLOSE request so the target app can prompt to save.</summary>
    public static bool RequestClose(IntPtr handle)
    {
        if (handle == IntPtr.Zero || !IsWindow(handle))
            return false;

        return PostMessage(handle, WmClose, IntPtr.Zero, IntPtr.Zero);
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
    private static extern int GetClassName(IntPtr handle, StringBuilder className, int maxCount);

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

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessage(IntPtr handle, uint message, IntPtr wParam, IntPtr lParam);
}
