using System.Runtime.InteropServices;

namespace CustomShell.Services;

/// <summary>
/// Receives native desktop-window lifecycle notifications. The UI can refresh the
/// running-app dock only when windows change, with a slow timer as a safety net.
/// </summary>
public sealed class WindowEventHookService : IDisposable
{
    private const uint EventSystemForeground = 0x0003;
    private const uint EventObjectCreate = 0x8000;
    private const uint EventObjectHide = 0x8003;
    private const uint EventObjectNameChange = 0x800C;
    private const int ObjectIdWindow = 0;
    private const int ChildIdSelf = 0;
    private const uint WineventOutOfContext = 0;
    private static readonly uint CurrentProcessId = (uint)Environment.ProcessId;

    private readonly WinEventProc _callback;
    private readonly List<IntPtr> _hooks = new();
    private bool _disposed;

    public event EventHandler? WindowsChanged;

    public bool IsFullyHooked => _hooks.Count == 3;

    public WindowEventHookService()
    {
        // Keep a strong reference for the lifetime of the native hooks.
        _callback = OnWinEvent;
    }

    public bool Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (IsFullyHooked)
            return true;

        Stop();

        AddHook(EventSystemForeground, EventSystemForeground);
        AddHook(EventObjectCreate, EventObjectHide);
        AddHook(EventObjectNameChange, EventObjectNameChange);

        if (IsFullyHooked)
            return true;

        // Do not leave a partial subscription active; the caller will use polling.
        Stop();
        return false;
    }

    public void Stop()
    {
        foreach (var hook in _hooks)
        {
            try
            {
                _ = UnhookWinEvent(hook);
            }
            catch (DllNotFoundException)
            {
                // Windows is shutting down or the native API is unavailable.
            }
            catch (EntryPointNotFoundException)
            {
                // Cleanup is best-effort on unusual Windows environments.
            }
        }

        _hooks.Clear();
    }

    private void AddHook(uint eventMin, uint eventMax)
    {
        try
        {
            var hook = SetWinEventHook(
                eventMin,
                eventMax,
                IntPtr.Zero,
                _callback,
                0,
                0,
                WineventOutOfContext);

            if (hook != IntPtr.Zero)
                _hooks.Add(hook);
        }
        catch (DllNotFoundException)
        {
            // Caller falls back to low-frequency polling.
        }
        catch (EntryPointNotFoundException)
        {
            // Caller falls back to low-frequency polling.
        }
    }

    private void OnWinEvent(
        IntPtr hook,
        uint eventType,
        IntPtr window,
        int objectId,
        int childId,
        uint eventThread,
        uint eventTime)
    {
        try
        {
            if (window == IntPtr.Zero || objectId != ObjectIdWindow || childId != ChildIdSelf)
                return;

            _ = GetWindowThreadProcessId(window, out var processId);
            if (processId == CurrentProcessId)
                return;

            WindowsChanged?.Invoke(this, EventArgs.Empty);
        }
        catch
        {
            // Never allow a managed exception to cross the unmanaged callback boundary.
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        Stop();
        _disposed = true;
    }

    private delegate void WinEventProc(
        IntPtr hook,
        uint eventType,
        IntPtr window,
        int objectId,
        int childId,
        uint eventThread,
        uint eventTime);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWinEventHook(
        uint eventMin,
        uint eventMax,
        IntPtr module,
        WinEventProc callback,
        uint processId,
        uint threadId,
        uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWinEvent(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
}
