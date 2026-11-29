using CustomShell.Services;
using Xunit;

namespace CustomShell.Tests;

public sealed class MediaIslandTextFormatterTests
{
    [Fact]
    public void MissingSessionShowsNothingPlaying()
    {
        Assert.Equal("Nothing playing", MediaIslandTextFormatter.Format(null));
    }

    [Fact]
    public void TrackAndArtistAreCombined()
    {
        var snapshot = new MediaSessionSnapshot("Blue Monday", "New Order", "player", true);

        Assert.Equal("Blue Monday — New Order", MediaIslandTextFormatter.Format(snapshot));
    }

    [Fact]
    public void MissingArtistShowsTrackTitleOnly()
    {
        var snapshot = new MediaSessionSnapshot("Blue Monday", "", "player", true);

        Assert.Equal("Blue Monday", MediaIslandTextFormatter.Format(snapshot));
    }

    [Fact]
    public void BlankTitleUsesSafeFallback()
    {
        var snapshot = new MediaSessionSnapshot(" ", "", "player", false);

        Assert.Equal("Unknown track", MediaIslandTextFormatter.Format(snapshot));
    }

    [Fact]
    public void MetadataWhitespaceIsTrimmed()
    {
        var snapshot = new MediaSessionSnapshot("  Track  ", "  Artist  ", "player", false);

        Assert.Equal("Track — Artist", MediaIslandTextFormatter.Format(snapshot));
    }
}
