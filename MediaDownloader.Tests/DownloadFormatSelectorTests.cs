using MediaDownloader.Models;
using MediaDownloader.Services;
using Xunit;

namespace MediaDownloader.Tests;

public sealed class DownloadFormatSelectorTests
{
    [Fact]
    public void CombinedVideoAndAudioFormatUsesItsOwnFormatId()
    {
        var format = new MediaFormat
        {
            FormatId = "18",
            VideoCodec = "avc1",
            AudioCodec = "mp4a"
        };

        Assert.Equal("18", DownloadFormatSelector.Build(format));
    }

    [Fact]
    public void VideoOnlyFormatIsRejected()
    {
        var format = new MediaFormat
        {
            FormatId = "137",
            VideoCodec = "avc1",
            AudioCodec = "none"
        };

        var exception = Assert.Throws<ArgumentException>(
            () => DownloadFormatSelector.Build(format));

        Assert.Contains("already contain audio", exception.Message);
    }

    [Fact]
    public void AudioOnlyFormatUsesItsOwnFormatId()
    {
        var format = new MediaFormat
        {
            FormatId = "140",
            VideoCodec = "none",
            AudioCodec = "mp4a"
        };

        Assert.Equal("140", DownloadFormatSelector.Build(format));
    }

    [Fact]
    public void FormatWithoutAnAudioCodecIsRejected()
    {
        var format = new MediaFormat
        {
            FormatId = "unknown",
            VideoCodec = "none",
            AudioCodec = null
        };

        Assert.Throws<ArgumentException>(() => DownloadFormatSelector.Build(format));
    }
}
