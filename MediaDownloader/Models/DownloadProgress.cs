namespace MediaDownloader.Models;

public sealed record DownloadProgress(
    double? Percentage,
    string Speed,
    string Eta,
    string? FilePath = null);
