using System.Text.Json;
using CustomShell.Models;

namespace CustomShell.Services;

/// <summary>Parses the built-in Windows Get-StartApps catalog into launchable AppsFolder targets.</summary>
public static class PackagedAppCatalogReader
{
    public static IReadOnlyList<LaunchableApp> Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return Array.Empty<LaunchableApp>();

        using var document = JsonDocument.Parse(json);
        var items = document.RootElement.ValueKind == JsonValueKind.Array
            ? document.RootElement.EnumerateArray().ToArray()
            : document.RootElement.ValueKind == JsonValueKind.Object
                ? new[] { document.RootElement }
                : Array.Empty<JsonElement>();

        var results = new Dictionary<string, LaunchableApp>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            if (item.ValueKind != JsonValueKind.Object ||
                !TryGetString(item, "Name", out var name) ||
                !TryGetString(item, "AppID", out var appId))
                continue;

            name = name.Trim();
            appId = appId.Trim();
            if (name.Length == 0 || appId.Length == 0 ||
                appId.Contains('\r') || appId.Contains('\n'))
                continue;

            // Explorer resolves the AppsFolder moniker and delegates activation to Windows.
            results.TryAdd(appId, new LaunchableApp(
                name,
                "explorer.exe",
                "Packaged apps",
                $"shell:AppsFolder\\{appId}",
                "explorer.exe"));
        }

        return results.Values.OrderBy(app => app.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static bool TryGetString(JsonElement item, string property, out string value)
    {
        value = string.Empty;
        if (!item.TryGetProperty(property, out var element) || element.ValueKind != JsonValueKind.String)
            return false;

        value = element.GetString() ?? string.Empty;
        return true;
    }
}