using MediaDownloader.Models;

namespace MediaDownloader.Services;

/// <summary>Builds yt-dlp selectors for combined, separate-stream and audio-only formats.</summary>
public static class DownloadFormatSelector
{
    public static string Build(MediaFormat format)
    {
        ArgumentNullException.ThrowIfNull(format);

        if (!format.HasVideo && !format.HasAudio)
            throw new ArgumentException("The selected format does not contain a usable audio or video stream.", nameof(format));

        if (format.HasVideo && !format.HasAudio)
            return $"{format.FormatId}+bestaudio/best";

        return format.FormatId;
    }
}
