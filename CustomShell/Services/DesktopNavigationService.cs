namespace CustomShell.Services;

/// <summary>Invokes Windows' built-in virtual desktop keyboard commands.</summary>
public static class DesktopNavigationService
{
    private const byte VkLWin = 0x5B;
    private const byte VkControl = 0x11;
    private const byte VkLeft = 0x25;
    private const byte VkRight = 0x27;
    private const byte VkD = 0x44;
    private const byte VkTab = 0x09;
    private const uint KeyEventKeyUp = 0x0002;

    public static void Previous() => SendChord(VkLWin, VkControl, VkLeft);
    public static void Next() => SendChord(VkLWin, VkControl, VkRight);
    public static void Create() => SendChord(VkLWin, VkControl, VkD);
    public static void OpenQuickSettings() => SendChord(VkLWin, 0x41);
    public static void OpenNotifications() => SendChord(VkLWin, 0x4E);
    public static void OpenClipboardHistory() => SendChord(VkLWin, 0x56);
    public static void OpenWidgets() => SendChord(VkLWin, 0x57);
    public static void OpenTaskView() => SendChord(VkLWin, VkTab);

    private static void SendChord(params byte[] keys)
    {
        foreach (var key in keys)
            keybd_event(key, 0, 0, UIntPtr.Zero);

        for (var index = keys.Length - 1; index >= 0; index--)
            keybd_event(keys[index], 0, KeyEventKeyUp, UIntPtr.Zero);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern void keybd_event(byte virtualKey, byte scanCode, uint flags, UIntPtr extraInfo);
}
