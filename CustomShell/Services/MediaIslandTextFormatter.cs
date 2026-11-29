namespace CustomShell.Services;

/// <summary>Creates a compact, readable label for the top-bar media pill.</summary>
public static class MediaIslandTextFormatter
{
    public static string Format(MediaSessionSnapshot? snapshot)
    {
        if (snapshot is null)
            return "Nothing playing";

        var title = string.IsNullOrWhiteSpace(snapshot.Title)
            ? "Unknown track"
            : snapshot.Title.Trim();
        var artist = snapshot.Artist?.Trim();

        return string.IsNullOrWhiteSpace(artist)
            ? title
            : $"{title} — {artist}";
    }
}
