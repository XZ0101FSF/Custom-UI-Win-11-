using System.Text.Json;
using System.IO;
using CustomShell.Models;

namespace CustomShell.Services;

/// <summary>Small local settings store with safe defaults and atomic replacement.</summary>
public static class ShellSettingsService
{
    private static readonly object Sync = new();
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static ShellSettings? _current;

    public static event EventHandler? SettingsChanged;

    public static ShellSettings Current
    {
        get
        {
            lock (Sync)
                return _current ??= LoadCore();
        }
    }

    public static void Save(ShellSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!Enum.IsDefined(typeof(DockAlignmentOption), settings.DockAlignment))
            settings.DockAlignment = DockAlignmentOption.Center;

        var fullPath = GetSettingsPath();
        var directory = Path.GetDirectoryName(fullPath)!;
        Directory.CreateDirectory(directory);
        var tempPath = fullPath + ".tmp";
        var json = JsonSerializer.Serialize(settings, JsonOptions);

        lock (Sync)
        {
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, fullPath, overwrite: true);
            _current = settings;
        }

        SettingsChanged?.Invoke(null, EventArgs.Empty);
    }

    private static ShellSettings LoadCore()
    {
        try
        {
            var path = GetSettingsPath();
            if (!File.Exists(path))
                return new ShellSettings();

            var settings = JsonSerializer.Deserialize<ShellSettings>(File.ReadAllText(path), JsonOptions)
                ?? new ShellSettings();
            settings.PinnedApps ??= PinnedAppInfo.CreateDefaults();
            if (!Enum.IsDefined(typeof(DockAlignmentOption), settings.DockAlignment))
                settings.DockAlignment = DockAlignmentOption.Center;
            return settings;
        }
        catch
        {
            // A malformed or inaccessible preferences file must not prevent shell startup.
            return new ShellSettings();
        }
    }

    private static string GetSettingsPath() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CustomShell",
            "settings.json");
}
