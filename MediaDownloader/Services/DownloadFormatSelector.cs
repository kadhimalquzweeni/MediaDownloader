using MediaDownloader.Models;

namespace MediaDownloader.Services;

/// <summary>
/// Builds selectors only for formats that can be downloaded as a single stream.
/// Video-only formats are deliberately unsupported because this application does
/// not merge separate video and audio streams.
/// </summary>
public static class DownloadFormatSelector
{
    public static string Build(MediaFormat format)
    {
        ArgumentNullException.ThrowIfNull(format);

        if (!format.HasAudio)
        {
            throw new ArgumentException(
                "Only formats that already contain audio, or audio-only formats, are supported.",
                nameof(format));
        }

        return format.FormatId;
    }
}
