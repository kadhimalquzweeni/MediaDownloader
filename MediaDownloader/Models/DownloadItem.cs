using CommunityToolkit.Mvvm.ComponentModel;

namespace MediaDownloader.Models;

public partial class DownloadItem : ObservableObject
{
    public DownloadItem(string url, string title, string formatId, string formatSelector)
    {
        Id = Guid.NewGuid();
        Url = url;
        Title = title;
        FormatId = formatId;
        FormatSelector = formatSelector;
    }

    public Guid Id { get; }
    public string Url { get; }
    public string FormatId { get; }
    public string FormatSelector { get; }

    [ObservableProperty]
    private string title = string.Empty;

    [ObservableProperty]
    private string status = "Queued";

    [ObservableProperty]
    private double progress;

    [ObservableProperty]
    private string speed = "—";

    [ObservableProperty]
    private string eta = "—";

    [ObservableProperty]
    private string? filePath;

    [ObservableProperty]
    private string? errorMessage;

    public string ProgressDisplay => $"{Progress:0.0}%";
    public bool CanRetry => Status is "Failed" or "Cancelled";

    partial void OnProgressChanged(double value) =>
        OnPropertyChanged(nameof(ProgressDisplay));

    partial void OnStatusChanged(string value) =>
        OnPropertyChanged(nameof(CanRetry));
}
