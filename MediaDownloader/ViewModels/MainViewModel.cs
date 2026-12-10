using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaDownloader.Models;
using MediaDownloader.Services;

namespace MediaDownloader.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly YtDlpService _ytDlpService;

    public MainViewModel(YtDlpService ytDlpService)
    {
        _ytDlpService = ytDlpService;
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
    private string? errorMessage;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private MediaMetadata? media;

    [ObservableProperty]
    private MediaFormat? selectedFormat;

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
        }
        finally
        {
            IsBusy = false;
        }
    }
}
