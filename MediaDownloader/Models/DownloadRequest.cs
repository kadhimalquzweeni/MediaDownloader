namespace MediaDownloader.Models;

public sealed record DownloadRequest(
    string Url,
    string FormatSelector,
    string OutputDirectory);
