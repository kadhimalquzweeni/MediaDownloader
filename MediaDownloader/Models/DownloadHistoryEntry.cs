namespace MediaDownloader.Models;

public sealed record DownloadHistoryEntry(
    string Title,
    string Url,
    string FormatId,
    string? FilePath,
    DateTimeOffset CompletedAt);
