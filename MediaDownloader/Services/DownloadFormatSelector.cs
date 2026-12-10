using MediaDownloader.Models;

namespace MediaDownloader.Services;

public static class DownloadFormatSelector
{
    public static string Build(MediaFormat format)
    {
        ArgumentNullException.ThrowIfNull(format);

        if (format.HasVideo && !format.HasAudio)
            return $"{format.FormatId}+bestaudio/best";

        return format.FormatId;
    }

    public static bool RequiresFfmpeg(string selector) =>
        selector.Contains('+');
}
