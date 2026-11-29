using Windows.Media.Control;

namespace CustomShell.Services;

public sealed record MediaSessionSnapshot(
    string Title,
    string Artist,
    string SourceApp,
    bool IsPlaying);

/// <summary>
/// Wraps Windows' global media-session API. The manager and current-session events
/// invalidate the top-bar island; metadata is fetched only after coalesced changes
/// and while the media popup is visible.
/// </summary>
public sealed class MediaSessionService
{
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _observedSession;
    private bool _isMonitoring;
    private bool _monitoringRequested;

    public event EventHandler? SnapshotInvalidated;

    public async Task StartMonitoringAsync()
    {
        if (_isMonitoring || _monitoringRequested)
            return;

        _monitoringRequested = true;
        var manager = await GetManagerAsync();
        if (!_monitoringRequested || manager is null)
        {
            _monitoringRequested = false;
            return;
        }

        manager.CurrentSessionChanged += Manager_CurrentSessionChanged;
        manager.SessionsChanged += Manager_SessionsChanged;
        _isMonitoring = true;

        ObserveCurrentSession(manager);
        SnapshotInvalidated?.Invoke(this, EventArgs.Empty);
    }

    public void StopMonitoring()
    {
        _monitoringRequested = false;
        if (!_isMonitoring)
            return;

        if (_manager is not null)
        {
            _manager.CurrentSessionChanged -= Manager_CurrentSessionChanged;
            _manager.SessionsChanged -= Manager_SessionsChanged;
        }

        ObserveSession(null);
        _isMonitoring = false;
    }

    public async Task<MediaSessionSnapshot?> GetCurrentSnapshotAsync()
    {
        try
        {
            var session = (await GetManagerAsync())?.GetCurrentSession();
            return await ReadSnapshotAsync(session);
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

    private void Manager_CurrentSessionChanged(
        GlobalSystemMediaTransportControlsSessionManager sender,
        CurrentSessionChangedEventArgs args)
    {
        ObserveCurrentSession(sender);
        SnapshotInvalidated?.Invoke(this, EventArgs.Empty);
    }

    private void Manager_SessionsChanged(
        GlobalSystemMediaTransportControlsSessionManager sender,
        SessionsChangedEventArgs args)
    {
        ObserveCurrentSession(sender);
        SnapshotInvalidated?.Invoke(this, EventArgs.Empty);
    }

    private void Session_MediaPropertiesChanged(
        GlobalSystemMediaTransportControlsSession sender,
        MediaPropertiesChangedEventArgs args) =>
        SnapshotInvalidated?.Invoke(this, EventArgs.Empty);

    private void Session_PlaybackInfoChanged(
        GlobalSystemMediaTransportControlsSession sender,
        PlaybackInfoChangedEventArgs args) =>
        SnapshotInvalidated?.Invoke(this, EventArgs.Empty);

    private void ObserveCurrentSession(GlobalSystemMediaTransportControlsSessionManager manager)
    {
        try
        {
            ObserveSession(manager.GetCurrentSession());
        }
        catch
        {
            ObserveSession(null);
        }
    }

    private void ObserveSession(GlobalSystemMediaTransportControlsSession? session)
    {
        if (ReferenceEquals(_observedSession, session))
            return;

        if (_observedSession is not null)
        {
            _observedSession.MediaPropertiesChanged -= Session_MediaPropertiesChanged;
            _observedSession.PlaybackInfoChanged -= Session_PlaybackInfoChanged;
        }

        _observedSession = session;

        if (_observedSession is not null)
        {
            _observedSession.MediaPropertiesChanged += Session_MediaPropertiesChanged;
            _observedSession.PlaybackInfoChanged += Session_PlaybackInfoChanged;
        }
    }

    private static async Task<MediaSessionSnapshot?> ReadSnapshotAsync(
        GlobalSystemMediaTransportControlsSession? session)
    {
        if (session is null)
            return null;

        var properties = await session.TryGetMediaPropertiesAsync();
        var playback = session.GetPlaybackInfo();
        var title = string.IsNullOrWhiteSpace(properties.Title) ? "Unknown track" : properties.Title.Trim();
        var artist = string.IsNullOrWhiteSpace(properties.Artist)
            ? properties.AlbumArtist?.Trim() ?? string.Empty
            : properties.Artist.Trim();

        return new MediaSessionSnapshot(
            title,
            artist,
            session.SourceAppUserModelId ?? string.Empty,
            playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing);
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
