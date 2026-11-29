using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace CustomShell.Services;

public sealed class GlobalHotKeyService : IDisposable
{
    private const int WmHotKey = 0x0312;
    public const uint ModAlt = 0x0001;
    public const uint ModControl = 0x0002;
    private const uint ModNoRepeat = 0x4000;

    private readonly HwndSource _source;
    private readonly Action _callback;
    private readonly int _hotKeyId;
    private bool _registered;

    public GlobalHotKeyService(IntPtr windowHandle, int hotKeyId, uint modifiers, uint virtualKey, Action callback)
    {
        if (windowHandle == IntPtr.Zero)
            throw new ArgumentException("A valid window handle is required.", nameof(windowHandle));

        _callback = callback ?? throw new ArgumentNullException(nameof(callback));
        _hotKeyId = hotKeyId;
        _source = HwndSource.FromHwnd(windowHandle)
            ?? throw new InvalidOperationException("Unable to attach the global hotkey to the main window.");

        _source.AddHook(WindowProc);
        _registered = RegisterHotKey(windowHandle, hotKeyId, modifiers | ModNoRepeat, virtualKey);
    }

    public bool IsRegistered => _registered;

    private IntPtr WindowProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != WmHotKey || wParam.ToInt32() != _hotKeyId)
            return IntPtr.Zero;

        // Do not allow exceptions to cross the native window-procedure boundary.
        handled = true;
        try
        {
            _callback();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Global hotkey {_hotKeyId} callback failed: {ex}");
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        _source.RemoveHook(WindowProc);
        if (_registered)
        {
            _ = UnregisterHotKey(_source.Handle, _hotKeyId);
            _registered = false;
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
