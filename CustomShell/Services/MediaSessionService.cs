using Windows.Media.Control;

namespace CustomShell.Services;

public sealed record MediaSessionSnapshot(
    string Title,
    string Artist,
    string SourceApp,
    bool IsPlaying);

/// <summary>
/// Thin wrapper around Windows' global media-session API. No audio is decoded or polled
/// continuously; the UI refreshes metadata only while the media panel is visible.
/// </summary>
public sealed class MediaSessionService
{
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private GlobalSystemMediaTransportControlsSessionManager? _manager;

    public async Task<MediaSessionSnapshot?> GetCurrentSnapshotAsync()
    {
        var manager = await GetManagerAsync().ConfigureAwait(false);
        if (manager is null)
            return null;

        var session = manager.GetCurrentSession();
        if (session is null)
            return null;

        var properties = await session.TryGetMediaPropertiesAsync().AsTask().ConfigureAwait(false);
        var playback = session.GetPlaybackInfo();
        var title = string.IsNullOrWhiteSpace(properties.Title)
            ? "Unknown track"
            : properties.Title;
        var artist = string.IsNullOrWhiteSpace(properties.Artist)
            ? properties.AlbumArtist ?? string.Empty
            : properties.Artist;

        return new MediaSessionSnapshot(
            title,
            artist,
            session.SourceAppUserModelId ?? string.Empty,
            playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing);
    }

    public async Task<bool> TogglePlaybackAsync()
    {
        var session = (await GetManagerAsync().ConfigureAwait(false))?.GetCurrentSession();
        return session is not null && await session.TryTogglePlayPauseAsync().AsTask().ConfigureAwait(false);
    }

    public async Task<bool> SkipNextAsync()
    {
        var session = (await GetManagerAsync().ConfigureAwait(false))?.GetCurrentSession();
        return session is not null && await session.TrySkipNextAsync().AsTask().ConfigureAwait(false);
    }

    public async Task<bool> SkipPreviousAsync()
    {
        var session = (await GetManagerAsync().ConfigureAwait(false))?.GetCurrentSession();
        return session is not null && await session.TrySkipPreviousAsync().AsTask().ConfigureAwait(false);
    }

    private async Task<GlobalSystemMediaTransportControlsSessionManager?> GetManagerAsync()
    {
        if (_manager is not null)
            return _manager;

        await _initializationLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_manager is null)
                _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync()
                    .AsTask().ConfigureAwait(false);
        }
        catch (Exception)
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
