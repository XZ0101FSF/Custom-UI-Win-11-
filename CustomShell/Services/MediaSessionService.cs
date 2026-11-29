using Windows.Media.Control;

namespace CustomShell.Services;

public sealed record MediaSessionSnapshot(
    string Title,
    string Artist,
    string SourceApp,
    bool IsPlaying);

/// <summary>
/// Wraps Windows' global media-session API. Metadata is queried only while the media
/// panel is open; no audio is decoded and no permanent high-frequency polling is used.
/// </summary>
public sealed class MediaSessionService
{
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private GlobalSystemMediaTransportControlsSessionManager? _manager;

    public async Task<MediaSessionSnapshot?> GetCurrentSnapshotAsync()
    {
        try
        {
            var session = (await GetManagerAsync())?.GetCurrentSession();
            if (session is null)
                return null;

            var properties = await session.TryGetMediaPropertiesAsync();
            var playback = session.GetPlaybackInfo();
            var title = string.IsNullOrWhiteSpace(properties.Title) ? "Unknown track" : properties.Title;
            var artist = string.IsNullOrWhiteSpace(properties.Artist)
                ? properties.AlbumArtist ?? string.Empty
                : properties.Artist;

            return new MediaSessionSnapshot(
                title,
                artist,
                session.SourceAppUserModelId ?? string.Empty,
                playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing);
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> TogglePlaybackAsync()
    {
        try
        {
            var session = (await GetManagerAsync())?.GetCurrentSession();
            return session is not null && await session.TryTogglePlayPauseAsync();
        }
        catch { return false; }
    }

    public async Task<bool> SkipNextAsync()
    {
        try
        {
            var session = (await GetManagerAsync())?.GetCurrentSession();
            return session is not null && await session.TrySkipNextAsync();
        }
        catch { return false; }
    }

    public async Task<bool> SkipPreviousAsync()
    {
        try
        {
            var session = (await GetManagerAsync())?.GetCurrentSession();
            return session is not null && await session.TrySkipPreviousAsync();
        }
        catch { return false; }
    }

    private async Task<GlobalSystemMediaTransportControlsSessionManager?> GetManagerAsync()
    {
        if (_manager is not null)
            return _manager;

        await _initializationLock.WaitAsync();
        try
        {
            _manager ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        }
        catch
        {
            // Media integration is optional; unsupported or blocked sessions yield no player.
            return null;
        }
        finally
        {
            _initializationLock.Release();
        }

        return _manager;
    }
}
