namespace MediaDownloader.Models;

public sealed record MediaFormat
{
    public required string FormatId { get; init; }
    public string? Extension { get; init; }
    public string? Resolution { get; init; }
    public int? Height { get; init; }
    public string? FormatNote { get; init; }
    public string? VideoCodec { get; init; }
    public string? AudioCodec { get; init; }
    public long? FileSizeBytes { get; init; }
    public double? FramesPerSecond { get; init; }
    public int? BitrateKbps { get; init; }

    public bool HasVideo => !string.IsNullOrWhiteSpace(VideoCodec) &&
                            !string.Equals(VideoCodec, "none", StringComparison.OrdinalIgnoreCase);

    public bool HasAudio => !string.IsNullOrWhiteSpace(AudioCodec) &&
                            !string.Equals(AudioCodec, "none", StringComparison.OrdinalIgnoreCase);

    public bool IsAudioOnly => HasAudio && !HasVideo;
    public bool IsCombinedVideo => HasVideo && HasAudio;
    public bool RequiresAudioMerge => HasVideo && !HasAudio;

    public string FormatCategory => IsAudioOnly ? "Audio" : "Video";

    public string SizeDisplay => FileSizeBytes is > 0
        ? FormatBytes(FileSizeBytes.Value)
        : "Size unknown";

    public string DisplayName
    {
        get
        {
            var parts = new List<string> { FormatCategory, FormatId };

            if (!string.IsNullOrWhiteSpace(Resolution) && HasVideo)
                parts.Add(Resolution);

            if (!string.IsNullOrWhiteSpace(Extension))
                parts.Add(Extension.ToUpperInvariant());

            if (IsAudioOnly && BitrateKbps is > 0)
                parts.Add($"{BitrateKbps} kbps");

            if (HasVideo && FramesPerSecond is > 0)
                parts.Add($"{FramesPerSecond:0.#} FPS");

            if (RequiresAudioMerge)
                parts.Add("Audio merged to MP4");

            if (!string.IsNullOrWhiteSpace(FormatNote))
                parts.Add(FormatNote);

            parts.Add(SizeDisplay);
            return string.Join(" · ", parts);
        }
    }

    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double size = bytes;
        var unit = 0;

        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return $"{size:0.##} {units[unit]}";
    }
}
