using System.Windows;
using System.Windows.Threading;
using CustomShell.Services;

namespace CustomShell;

public partial class MediaPopupWindow : Window
{
    private readonly MediaSessionService _media;
    private readonly DispatcherTimer _refreshTimer = new();
    private bool _refreshing;

    public MediaPopupWindow(MediaSessionService? media = null)
    {
        _media = media ?? new MediaSessionService();
        InitializeComponent();
        _refreshTimer.Interval = TimeSpan.FromSeconds(3);
        _refreshTimer.Tick += async (_, _) => await RefreshSessionAsync();
    }

    public void Present()
    {
        var shouldAnimate = !IsVisible;
        if (shouldAnimate)
            Show();
        if (shouldAnimate)
            WindowAnimationService.PopIn(this);
        Activate();
        _ = RefreshSessionAsync();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Top + 54;
        _ = RefreshSessionAsync();
    }

    private void Window_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
        {
            _refreshTimer.Start();
            _ = RefreshSessionAsync();
        }
        else
        {
            _refreshTimer.Stop();
        }
    }

    private void Window_Closed(object? sender, EventArgs e) => _refreshTimer.Stop();

    private async Task RefreshSessionAsync()
    {
        if (_refreshing || !IsVisible)
            return;

        _refreshing = true;
        try
        {
            var snapshot = await _media.GetCurrentSnapshotAsync();
            if (snapshot is null)
            {
                TitleText.Text = "Nothing playing";
                ArtistText.Text = "Play media in a supported app";
                SourceText.Text = "Windows media session";
                StatusText.Text = "No active session";
                PlayButton.IsEnabled = false;
                PreviousButton.IsEnabled = false;
                NextButton.IsEnabled = false;
                return;
            }

            TitleText.Text = snapshot.Title;
            ArtistText.Text = snapshot.Artist;
            SourceText.Text = string.IsNullOrWhiteSpace(snapshot.SourceApp)
                ? "Windows media session"
                : snapshot.SourceApp;
            StatusText.Text = snapshot.IsPlaying ? "Playing" : "Paused";
            PlayButton.Content = snapshot.IsPlaying ? "Ⅱ" : "▶";
            PlayButton.IsEnabled = true;
            PreviousButton.IsEnabled = true;
            NextButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            TitleText.Text = "Media controls unavailable";
            ArtistText.Text = "Windows did not return a media session";
            SourceText.Text = ex.GetType().Name;
            StatusText.Text = "Unavailable";
            PlayButton.IsEnabled = false;
            PreviousButton.IsEnabled = false;
            NextButton.IsEnabled = false;
        }
        finally
        {
            _refreshing = false;
        }
    }

    private async void PlayPause_Click(object sender, RoutedEventArgs e)
    {
        await _media.TogglePlaybackAsync();
        await RefreshSessionAsync();
    }

    private async void Previous_Click(object sender, RoutedEventArgs e)
    {
        await _media.SkipPreviousAsync();
        await RefreshSessionAsync();
    }

    private async void Next_Click(object sender, RoutedEventArgs e)
    {
        await _media.SkipNextAsync();
        await RefreshSessionAsync();
    }
}
