using System.Runtime.InteropServices;

namespace CustomShell.Services;

/// <summary>
/// Owns one native DWM thumbnail relationship. The Desktop Window Manager
/// renders the live source window into a top-level destination window.
/// </summary>
public sealed class DwmThumbnailService : IDisposable
{
    private const uint TnpRectDestination = 0x00000001;
    private const uint TnpOpacity = 0x00000004;
    private const uint TnpVisible = 0x00000008;
    private const uint TnpSourceClientAreaOnly = 0x00000010;
    private IntPtr _thumbnail;

    public bool Attach(IntPtr destinationWindow, IntPtr sourceWindow, ThumbnailRect destination)
    {
        Dispose();

        if (destinationWindow == IntPtr.Zero || sourceWindow == IntPtr.Zero)
            return false;

        try
        {
            var result = DwmRegisterThumbnail(destinationWindow, sourceWindow, out var thumbnail);
            if (result < 0 || thumbnail == IntPtr.Zero)
                return false;

            _thumbnail = thumbnail;
            if (Update(destination))
                return true;

            Dispose();
            return false;
        }
        catch (DllNotFoundException)
        {
            Dispose();
            return false;
        }
        catch (EntryPointNotFoundException)
        {
            Dispose();
            return false;
        }
    }

    public bool Update(ThumbnailRect destination)
    {
        if (_thumbnail == IntPtr.Zero)
            return false;

        var properties = new DwmThumbnailProperties
        {
            Flags = TnpRectDestination | TnpOpacity | TnpVisible | TnpSourceClientAreaOnly,
            Destination = new NativeRect
            {
                Left = destination.Left,
                Top = destination.Top,
                Right = destination.Right,
                Bottom = destination.Bottom
            },
            Opacity = byte.MaxValue,
            Visible = true,
            SourceClientAreaOnly = false
        };

        try
        {
            return DwmUpdateThumbnailProperties(_thumbnail, ref properties) >= 0;
        }
        catch (DllNotFoundException)
        {
            return false;
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        if (_thumbnail == IntPtr.Zero)
            return;

        _ = DwmUnregisterThumbnail(_thumbnail);
        _thumbnail = IntPtr.Zero;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DwmThumbnailProperties
    {
        public uint Flags;
        public NativeRect Destination;
        public NativeRect Source;
        public byte Opacity;
        [MarshalAs(UnmanagedType.Bool)]
        public bool Visible;
        [MarshalAs(UnmanagedType.Bool)]
        public bool SourceClientAreaOnly;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmRegisterThumbnail(
        IntPtr destinationWindow,
        IntPtr sourceWindow,
        out IntPtr thumbnailId);

    [DllImport("dwmapi.dll")]
    private static extern int DwmUpdateThumbnailProperties(
        IntPtr thumbnailId,
        ref DwmThumbnailProperties properties);

    [DllImport("dwmapi.dll")]
    private static extern int DwmUnregisterThumbnail(IntPtr thumbnailId);
}

public readonly record struct ThumbnailRect(int Left, int Top, int Right, int Bottom);
