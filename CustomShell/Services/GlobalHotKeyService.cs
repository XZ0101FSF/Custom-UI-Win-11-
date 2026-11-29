using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace CustomShell.Services;

public sealed class GlobalHotKeyService : IDisposable
{
    private const int WmHotKey = 0x0312;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const int HotKeyId = 0x51A7;
    private const uint VkSpace = 0x20;

    private readonly HwndSource _source;
    private readonly Action _callback;
    private bool _registered;

    public GlobalHotKeyService(IntPtr windowHandle, Action callback)
    {
        _callback = callback;
        _source = HwndSource.FromHwnd(windowHandle)
            ?? throw new InvalidOperationException("Unable to attach the launcher hotkey to the main window.");

        _source.AddHook(WindowProc);
        _registered = RegisterHotKey(windowHandle, HotKeyId, ModControl | ModAlt, VkSpace);
    }

    public bool IsRegistered => _registered;

    private IntPtr WindowProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmHotKey && wParam.ToInt32() == HotKeyId)
        {
            handled = true;
            _callback();
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        _source.RemoveHook(WindowProc);
        if (_registered)
        {
            UnregisterHotKey(_source.Handle, HotKeyId);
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
