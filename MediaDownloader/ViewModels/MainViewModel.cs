using System.ComponentModel;
using System.IO;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaDownloader.Models;
using Microsoft.Win32;
using MediaDownloader.Services;

namespace MediaDownloader.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly YtDlpService _ytDlpService;
    private readonly YtDlpDownloadService _downloadService;
    private readonly AppSettingsService _settingsService;
    private readonly DownloadHistoryService _historyService;
    private readonly AppLogService _logService;
    private readonly Dictionary<Guid, CancellationTokenSource> _activeDownloads = [];
    private bool _queueRunning;
    private DownloadItem? _observedSelectedDownload;

    public MainViewModel(
        YtDlpService ytDlpService,
        YtDlpDownloadService downloadService,
        AppSettingsService settingsService,
        DownloadHistoryService historyService,
        FfmpegService ffmpegService,
        AppLogService logService)
    {
        _ytDlpService = ytDlpService;
        _downloadService = downloadService;
        _settingsService = settingsService;
        _historyService = historyService;
        _logService = logService;

        OutputDirectory = _settingsService.Load().OutputDirectory;
        foreach (var entry in _historyService.Load())
            DownloadHistory.Add(entry);

        FfmpegStatusMessage = ffmpegService.TryGetFfmpegPath(out _)
            ? "FFmpeg available"
            : "FFmpeg not found — separate audio/video formats need FFmpeg";

        StatusMessage = _ytDlpService.TryGetExecutablePath(out _)
            ? "Ready. Paste a media URL to inspect it."
            : "yt-dlp was not found. Add yt-dlp.exe to the application's tools folder or PATH.";
    }

    [ObservableProperty]
    private string windowTitle = "MediaDownloader";

    [ObservableProperty]
    private string mediaUrl = string.Empty;

    [ObservableProperty]
    private string statusMessage = "Ready";

    [ObservableProperty]
    private string ffmpegStatusMessage = string.Empty;

    [ObservableProperty]
    private string ytDlpVersionMessage = "yt-dlp version not checked";

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private MediaMetadata? media;

    [ObservableProperty]
    private MediaFormat? selectedFormat;

    [ObservableProperty]
    private string outputDirectory;

    [ObservableProperty]
    private DownloadItem? selectedDownload;

    public ObservableCollection<DownloadItem> DownloadQueue { get; } = [];
    public ObservableCollection<DownloadHistoryEntry> DownloadHistory { get; } = [];

    partial void OnMediaChanged(MediaMetadata? value) => EnqueueDownloadCommand.NotifyCanExecuteChanged();
    partial void OnSelectedFormatChanged(MediaFormat? value) => EnqueueDownloadCommand.NotifyCanExecuteChanged();
    partial void OnOutputDirectoryChanged(string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            _ = _settingsService.SaveAsync(new AppSettings { OutputDirectory = value });
        EnqueueDownloadCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedDownloadChanged(DownloadItem? value)
    {
        if (_observedSelectedDownload is not null)
            _observedSelectedDownload.PropertyChanged -= OnSelectedDownloadPropertyChanged;

        _observedSelectedDownload = value;
        if (_observedSelectedDownload is not null)
            _observedSelectedDownload.PropertyChanged += OnSelectedDownloadPropertyChanged;

        NotifySelectedDownloadCommands();
    }

    private void OnSelectedDownloadPropertyChanged(object? sender, PropertyChangedEventArgs e) =>
        NotifySelectedDownloadCommands();

    private void NotifySelectedDownloadCommands()
    {
        CancelSelectedDownloadCommand.NotifyCanExecuteChanged();
        RetrySelectedDownloadCommand.NotifyCanExecuteChanged();
        RemoveSelectedDownloadCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(IncludeCancelCommand = true)]
    private async Task InspectMediaAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(MediaUrl))
        {
            ErrorMessage = "Enter a media URL first.";
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        Media = null;
        SelectedFormat = null;
        StatusMessage = "Inspecting media…";

        try
        {
            Media = await _ytDlpService.GetMediaInfoAsync(MediaUrl, cancellationToken);
            await _logService.WriteAsync("INFO", "Media inspection completed successfully.");
            SelectedFormat = Media.Formats.FirstOrDefault();
            StatusMessage = Media.Formats.Count == 0
                ? "Media found, but yt-dlp did not report any selectable formats."
                : $"Media information loaded. {Media.Formats.Count} formats available.";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Media inspection cancelled.";
        }
        catch (Exception exception)
        {
            ErrorMessage = exception.Message;
            StatusMessage = "Could not inspect this URL.";
            await _logService.WriteAsync("ERROR", "Media inspection failed.", exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void BrowseOutputDirectory()
    {
        var initialDirectory = Directory.Exists(OutputDirectory)
            ? OutputDirectory
            : Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);

        var dialog = new OpenFolderDialog
        {
            Title = "Choose download folder",
            InitialDirectory = initialDirectory
        };

        if (dialog.ShowDialog() == true)
            OutputDirectory = dialog.FolderName;
    }

    [RelayCommand]
    private async Task CheckYtDlpVersionAsync()
    {
        YtDlpVersionMessage = "Checking yt-dlp…";
        try
        {
            var version = await _ytDlpService.GetVersionAsync();
            YtDlpVersionMessage = $"yt-dlp {version}";
            await _logService.WriteAsync("INFO", $"Detected yt-dlp version {version}.");
        }
        catch (Exception exception)
        {
            YtDlpVersionMessage = "yt-dlp unavailable";
            await _logService.WriteAsync("ERROR", "Could not read the yt-dlp version.", exception);
        }
    }

    private bool CanEnqueueDownload() =>
        Media is not null && SelectedFormat is not null &&
        !string.IsNullOrWhiteSpace(OutputDirectory) && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanEnqueueDownload))]
    private void EnqueueDownload()
    {
        if (Media is null || SelectedFormat is null)
            return;

        var format = SelectedFormat;
        var item = new DownloadItem(
            Media.WebpageUrl ?? MediaUrl,
            Media.Title,
            format.FormatId,
            DownloadFormatSelector.Build(format));

        DownloadQueue.Add(item);
        _ = _logService.WriteAsync("INFO", $"Queued download: {item.Title} (format {item.FormatId}).");
        SelectedDownload = item;
        StatusMessage = $"Added “{item.Title}” to the download queue.";
        _ = ProcessQueueAsync();
    }

    private async Task ProcessQueueAsync()
    {
        if (_queueRunning)
            return;

        _queueRunning = true;
        try
        {
            while (DownloadQueue.FirstOrDefault(item => item.Status == "Queued") is { } item)
            {
                using var cancellation = new CancellationTokenSource();
                _activeDownloads[item.Id] = cancellation;
                item.Status = "Downloading";
                await _logService.WriteAsync("INFO", $"Download started: {item.Title} (format {item.FormatId}).");
                item.ErrorMessage = null;
                item.Speed = "—";
                item.Eta = "—";

                var progress = new Progress<DownloadProgress>(value =>
                {
                    if (value.Percentage is double percentage)
                        item.Progress = Math.Clamp(percentage, 0, 100);
                    item.Speed = value.Speed;
                    item.Eta = value.Eta;
                    if (!string.IsNullOrWhiteSpace(value.FilePath))
                        item.FilePath = value.FilePath;
                });

                try
                {
                    var path = await _downloadService.DownloadAsync(
                        new DownloadRequest(item.Url, item.FormatSelector, OutputDirectory),
                        progress,
                        cancellation.Token);

                    item.FilePath = path ?? item.FilePath;
                    item.Progress = 100;
                    item.Status = "Completed";
                    item.Speed = "—";
                    item.Eta = "—";
                    var historyEntry = new DownloadHistoryEntry(
                        item.Title, item.Url, item.FormatId, item.FilePath, DateTimeOffset.Now);
                    DownloadHistory.Insert(0, historyEntry);
                    try
                    {
                        await _historyService.AddAsync(historyEntry);
                    }
                    catch (Exception exception)
                    {
                        item.ErrorMessage = $"Downloaded, but history could not be saved: {exception.Message}";
                    }
                    StatusMessage = $"Completed: {item.Title}";
                    await _logService.WriteAsync("INFO", $"Download completed: {item.Title}.");
                }
                catch (OperationCanceledException)
                {
                    item.Status = "Cancelled";
                    item.Speed = "—";
                    item.Eta = "—";
                    StatusMessage = $"Cancelled: {item.Title}";
                    await _logService.WriteAsync("INFO", $"Download cancelled: {item.Title}.");
                }
                catch (Exception exception)
                {
                    item.Status = "Failed";
                    item.ErrorMessage = exception.Message;
                    item.Speed = "—";
                    item.Eta = "—";
                    StatusMessage = $"Download failed: {item.Title}";
                    await _logService.WriteAsync("ERROR", $"Download failed: {item.Title}.", exception);
                }
                finally
                {
                    _activeDownloads.Remove(item.Id);
                }
            }
        }
        finally
        {
            _queueRunning = false;
            if (DownloadQueue.Any(item => item.Status == "Queued"))
                _ = ProcessQueueAsync();
        }
    }

    private bool CanCancelSelectedDownload() =>
        SelectedDownload is not null &&
        (SelectedDownload.Status == "Queued" || SelectedDownload.Status == "Downloading");

    [RelayCommand(CanExecute = nameof(CanCancelSelectedDownload))]
    private void CancelSelectedDownload()
    {
        if (SelectedDownload is not { } item)
            return;

        if (_activeDownloads.TryGetValue(item.Id, out var cancellation))
            cancellation.Cancel();
        else if (item.Status == "Queued")
            item.Status = "Cancelled";

        CancelSelectedDownloadCommand.NotifyCanExecuteChanged();
    }

    private bool CanRetrySelectedDownload() => SelectedDownload?.CanRetry == true;

    [RelayCommand(CanExecute = nameof(CanRetrySelectedDownload))]
    private void RetrySelectedDownload()
    {
        if (SelectedDownload is not { CanRetry: true } item)
            return;

        item.Progress = 0;
        item.ErrorMessage = null;
        item.FilePath = null;
        item.Status = "Queued";
        EnsureQueueRunning();
    }

    private void EnsureQueueRunning()
    {
        if (!_queueRunning)
            _ = ProcessQueueAsync();
    }

    private bool CanRemoveSelectedDownload() =>
        SelectedDownload is not null &&
        SelectedDownload.Status != "Downloading";

    [RelayCommand(CanExecute = nameof(CanRemoveSelectedDownload))]
    private void RemoveSelectedDownload()
    {
        if (SelectedDownload is not { } item || item.Status == "Downloading")
            return;

        DownloadQueue.Remove(item);
        SelectedDownload = null;
    }
}
