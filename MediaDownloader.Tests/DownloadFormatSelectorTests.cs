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
    public void VideoOnlyFormatIsCombinedWithBestAudio()
    {
        var format = new MediaFormat
        {
            FormatId = "137",
            VideoCodec = "avc1",
            AudioCodec = "none"
        };

        Assert.Equal("137+bestaudio/best", DownloadFormatSelector.Build(format));
    }

    [Fact]
    public void VideoOnlyFormatDisplayExplainsAudioMerge()
    {
        var format = new MediaFormat
        {
            FormatId = "137",
            Extension = "mp4",
            VideoCodec = "avc1",
            AudioCodec = "none",
            Resolution = "1080p"
        };

        Assert.Contains("Video", format.DisplayName);
        Assert.Contains("Audio merged to MP4", format.DisplayName);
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

    [Fact]
    public void VideoFormatDisplayIncludesCategoryResolutionAndSize()
    {
        var format = new MediaFormat
        {
            FormatId = "18",
            VideoCodec = "avc1",
            AudioCodec = "mp4a",
            Resolution = "720p",
            FileSizeBytes = 1_572_864
        };

        Assert.Contains("Video", format.DisplayName);
        Assert.Contains("720p", format.DisplayName);
        Assert.Contains("1.5 MB", format.DisplayName);
    }

    [Fact]
    public void Mp4VideoFormatDisplayIdentifiesMp4Container()
    {
        var format = new MediaFormat
        {
            FormatId = "18",
            Extension = "mp4",
            VideoCodec = "avc1",
            AudioCodec = "mp4a",
            Resolution = "720p"
        };

        Assert.Contains("Video", format.DisplayName);
        Assert.Contains("MP4", format.DisplayName);
    }

    [Fact]
    public void AudioFormatDisplayIncludesCategoryAndBitrate()
    {
        var format = new MediaFormat
        {
            FormatId = "140",
            VideoCodec = "none",
            AudioCodec = "mp4a",
            Extension = "m4a",
            BitrateKbps = 128
        };

        Assert.Contains("Audio", format.DisplayName);
        Assert.Contains("128 kbps", format.DisplayName);
    }
}
