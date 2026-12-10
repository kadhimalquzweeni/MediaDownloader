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

    public string DisplayName
    {
        get
        {
            var parts = new List<string> { FormatId };

            if (!string.IsNullOrWhiteSpace(Resolution))
                parts.Add(Resolution);

            if (!string.IsNullOrWhiteSpace(Extension))
                parts.Add(Extension.ToUpperInvariant());

            if (IsAudioOnly)
                parts.Add("audio only");

            if (!string.IsNullOrWhiteSpace(FormatNote))
                parts.Add(FormatNote);

            return string.Join(" · ", parts);
        }
    }
}
