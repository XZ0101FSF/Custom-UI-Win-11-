using System.Runtime.InteropServices;

namespace CustomShell.Services;

public sealed class SystemStatusService
{
    private readonly object _cpuSync = new();
    private ulong? _lastIdle;
    private ulong? _lastKernel;
    private ulong? _lastUser;

    public (int? BatteryPercent, bool OnAcPower) GetBattery()
    {
        if (!GetSystemPowerStatus(out var status))
            return (null, false);

        if (status.BatteryLifePercent == 255)
            return (null, status.ACLineStatus == 1);

        return (status.BatteryLifePercent, status.ACLineStatus == 1);
    }

    public int? GetMemoryLoadPercent()
    {
        var memory = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        return GlobalMemoryStatusEx(ref memory) ? (int)memory.MemoryLoad : null;
    }

    /// <summary>Samples system CPU activity. The first call warms the counter and returns null.</summary>
    public int? GetCpuUsagePercent()
    {
        if (!GetSystemTimes(out var idle, out var kernel, out var user))
            return null;

        var idleNow = idle.ToUInt64();
        var kernelNow = kernel.ToUInt64();
        var userNow = user.ToUInt64();

        lock (_cpuSync)
        {
            if (_lastIdle is null || _lastKernel is null || _lastUser is null)
            {
                _lastIdle = idleNow;
                _lastKernel = kernelNow;
                _lastUser = userNow;
                return null;
            }

            var idleDelta = idleNow - _lastIdle.Value;
            var totalDelta = (kernelNow - _lastKernel.Value) + (userNow - _lastUser.Value);
            _lastIdle = idleNow;
            _lastKernel = kernelNow;
            _lastUser = userNow;

            if (totalDelta == 0)
                return null;

            var busyDelta = totalDelta > idleDelta ? totalDelta - idleDelta : 0;
            return Math.Clamp((int)Math.Round(busyDelta * 100d / totalDelta), 0, 100);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        public uint Low;
        public uint High;

        public readonly ulong ToUInt64() => ((ulong)High << 32) | Low;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public uint BatteryLifeTime;
        public uint BatteryFullLifeTime;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemPowerStatus(out SystemPowerStatus status);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out FileTime idleTime, out FileTime kernelTime, out FileTime userTime);
}
