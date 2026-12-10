using MediaDownloader.Models;
using MediaDownloader.Services;
using Xunit;

namespace MediaDownloader.Tests;

public sealed class DownloadFormatSelectorTests
{
    [Fact]
    public void ProgressiveFormatUsesItsOwnFormatId()
    {
        var format = new MediaFormat
        {
            FormatId = "18",
            VideoCodec = "avc1",
            AudioCodec = "mp4a"
        };

        Assert.Equal("18", DownloadFormatSelector.Build(format));
        Assert.False(DownloadFormatSelector.RequiresFfmpeg(DownloadFormatSelector.Build(format)));
    }

    [Fact]
    public void VideoOnlyFormatAddsBestAudioFallback()
    {
        var format = new MediaFormat
        {
            FormatId = "137",
            VideoCodec = "avc1",
            AudioCodec = "none"
        };

        var selector = DownloadFormatSelector.Build(format);

        Assert.Equal("137+bestaudio/best", selector);
        Assert.True(DownloadFormatSelector.RequiresFfmpeg(selector));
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
}
