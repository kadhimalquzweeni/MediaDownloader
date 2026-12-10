namespace MediaDownloader.Models;

public sealed record MediaMetadata
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public string? ThumbnailUrl { get; init; }
    public string? Uploader { get; init; }
    public string? Extractor { get; init; }
    public string? WebpageUrl { get; init; }
    public double? DurationSeconds { get; init; }
    public IReadOnlyList<MediaFormat> Formats { get; init; } = [];

    public string DurationDisplay
    {
        get
        {
            if (DurationSeconds is not double seconds || seconds < 0)
                return "Unknown duration";

            var duration = TimeSpan.FromSeconds(seconds);
            return duration.TotalHours >= 1
                ? duration.ToString(@"h\:mm\:ss")
                : duration.ToString(@"m\:ss");
        }
    }
}
