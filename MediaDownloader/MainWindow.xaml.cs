using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using MediaDownloader.Models;
using MediaDownloader.ViewModels;

namespace MediaDownloader;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void MinimizeWindow_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void ToggleMaximizeWindow_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;

    private void CloseWindow_Click(object sender, RoutedEventArgs e) => Close();

    private void ShowHome_Click(object sender, RoutedEventArgs e) => MainContentTabs.SelectedIndex = 0;
    private void ShowDownloads_Click(object sender, RoutedEventArgs e) => MainContentTabs.SelectedIndex = 1;
    private void ShowHistory_Click(object sender, RoutedEventArgs e) => MainContentTabs.SelectedIndex = 2;
    private void ShowSettings_Click(object sender, RoutedEventArgs e) => MainContentTabs.SelectedIndex = 3;

    private static string GetUserToolsDirectory() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MediaDownloader",
        "tools");

    private void DownloadYtDlp_Click(object sender, RoutedEventArgs e)
    {
        var toolsDirectory = GetUserToolsDirectory();
        var destination = Path.Combine(toolsDirectory, "yt-dlp.exe");
        var script = $@"
$ErrorActionPreference = 'Stop'
$url = 'https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe'
$tools = '{EscapePowerShellLiteral(toolsDirectory)}'
$destination = '{EscapePowerShellLiteral(destination)}'
try {{
    New-Item -ItemType Directory -Force -Path $tools | Out-Null
    Write-Host 'Downloading the latest yt-dlp for Windows...' -ForegroundColor Cyan
    Invoke-WebRequest -Uri $url -OutFile $destination
    & $destination --version
    if ($LASTEXITCODE -ne 0) {{ throw 'The downloaded yt-dlp executable failed its version check.' }}
    Write-Host ""yt-dlp downloaded and verified: $destination"" -ForegroundColor Green
}} catch {{
    Write-Host ""Download failed: $($_.Exception.Message)"" -ForegroundColor Red
}}
";
        RunPowerShell(script);
    }

    private void DownloadFfmpeg_Click(object sender, RoutedEventArgs e)
    {
        var toolsDirectory = GetUserToolsDirectory();
        var script = $@"
$ErrorActionPreference = 'Stop'
$tools = '{EscapePowerShellLiteral(toolsDirectory)}'
$temp = Join-Path $env:TEMP ('Media-Downloader-FFmpeg-' + [guid]::NewGuid().ToString('N'))
try {{
    New-Item -ItemType Directory -Force -Path $tools, $temp | Out-Null
    Write-Host 'Finding the latest static FFmpeg Windows build...' -ForegroundColor Cyan
    $release = Invoke-RestMethod -Uri 'https://api.github.com/repos/BtbN/FFmpeg-Builds/releases/latest' -Headers @{{ 'User-Agent' = 'Media Downloader' }}
    # Static GPL builds do not include the -shared suffix and do not need av* DLLs.
    $asset = $release.assets | Where-Object {{ $_.name -match '^ffmpeg-.*-win64-gpl\.zip$' -and $_.name -notmatch '-shared' }} | Select-Object -First 1
    if (-not $asset) {{ throw 'Could not find a static win64 GPL FFmpeg ZIP in the latest release.' }}
    $archive = Join-Path $temp 'ffmpeg.zip'
    Write-Host ""Downloading static build: $($asset.name)..."" -ForegroundColor Cyan
    Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $archive
    Write-Host 'Extracting FFmpeg...' -ForegroundColor Cyan
    Expand-Archive -LiteralPath $archive -DestinationPath $temp -Force
    $ffmpeg = Get-ChildItem -Path $temp -Filter 'ffmpeg.exe' -File -Recurse | Select-Object -First 1
    if (-not $ffmpeg) {{ throw 'The downloaded archive did not contain ffmpeg.exe.' }}

    Write-Host 'Checking that FFmpeg runs before installing it...' -ForegroundColor Cyan
    $versionOutput = & $ffmpeg.FullName -version 2>&1
    if ($LASTEXITCODE -ne 0) {{ throw 'The downloaded FFmpeg executable failed its version check.' }}

    $destination = Join-Path $tools 'ffmpeg.exe'
    Copy-Item -LiteralPath $ffmpeg.FullName -Destination $destination -Force
    Write-Host ""FFmpeg static build installed and verified: $destination"" -ForegroundColor Green
    Write-Host ($versionOutput | Select-Object -First 1) -ForegroundColor DarkGray
}} catch {{
    Write-Host ""Download failed: $($_.Exception.Message)"" -ForegroundColor Red
}} finally {{
    if (Test-Path $temp) {{ Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue }}
}}
";
        RunPowerShell(script);
    }

    private static string EscapePowerShellLiteral(string value) => value.Replace("'", "''");

    private void RunPowerShell(string script)
    {
        try
        {
            var encodedCommand = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            var startInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                UseShellExecute = true,
                WorkingDirectory = AppContext.BaseDirectory
            };
            startInfo.ArgumentList.Add("-NoExit");
            startInfo.ArgumentList.Add("-NoProfile");
            startInfo.ArgumentList.Add("-ExecutionPolicy");
            startInfo.ArgumentList.Add("Bypass");
            startInfo.ArgumentList.Add("-EncodedCommand");
            startInfo.ArgumentList.Add(encodedCommand);
            Process.Start(startInfo);
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                this,
                $"Could not start PowerShell.\n\n{exception.Message}",
                "Media Downloader",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private DownloadHistoryEntry? GetHistoryEntryFromContextMenu(object sender)
    {
        if (sender is FrameworkElement { DataContext: DownloadHistoryEntry directEntry })
            return directEntry;

        if (sender is FrameworkElement { Parent: ContextMenu menu } &&
            menu.PlacementTarget is DataGridRow row &&
            row.Item is DownloadHistoryEntry rowEntry)
            return rowEntry;

        if (sender is MenuItem { Parent: ContextMenu contextMenu } &&
            contextMenu.PlacementTarget is DataGridRow contextRow &&
            contextRow.Item is DownloadHistoryEntry contextEntry)
            return contextEntry;

        return (DataContext as MainViewModel)?.SelectedHistoryEntry;
    }

    private DownloadHistoryEntry? GetSelectedHistoryEntry() =>
        (DataContext as MainViewModel)?.SelectedHistoryEntry;

    private void OpenHistoryFile_Click(object sender, RoutedEventArgs e)
    {
        var entry = GetHistoryEntryFromContextMenu(sender) ?? GetSelectedHistoryEntry();
        if (entry is null || string.IsNullOrWhiteSpace(entry.FilePath) || !File.Exists(entry.FilePath))
        {
            MessageBox.Show(this, "The downloaded file could not be found.", "Media Downloader",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(entry.FilePath) { UseShellExecute = true });
        }
        catch (Exception exception) { ShowHistoryActionError("open the file", exception); }
    }

    private void OpenHistoryFolder_Click(object sender, RoutedEventArgs e)
    {
        var entry = GetHistoryEntryFromContextMenu(sender) ?? GetSelectedHistoryEntry();
        if (entry is null || string.IsNullOrWhiteSpace(entry.FilePath))
            return;

        try
        {
            var fullPath = Path.GetFullPath(entry.FilePath);
            var folder = File.Exists(fullPath) ? Path.GetDirectoryName(fullPath) : fullPath;
            if (!string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
            {
                if (File.Exists(fullPath))
                    Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{fullPath}\"") { UseShellExecute = true });
                else
                    Process.Start(new ProcessStartInfo("explorer.exe", $"{(char)34}{folder}{(char)34}") { UseShellExecute = true });
            }
            else
                MessageBox.Show(this, "The saved location could not be found.", "Media Downloader",
                    MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception exception) { ShowHistoryActionError("open the containing folder", exception); }
    }

    private void CopyHistoryPath_Click(object sender, RoutedEventArgs e)
    {
        var entry = GetHistoryEntryFromContextMenu(sender) ?? GetSelectedHistoryEntry();
        if (!string.IsNullOrWhiteSpace(entry?.FilePath))
            Clipboard.SetText(entry.FilePath);
    }

    private void CopyHistoryUrl_Click(object sender, RoutedEventArgs e)
    {
        var entry = GetHistoryEntryFromContextMenu(sender) ?? GetSelectedHistoryEntry();
        if (!string.IsNullOrWhiteSpace(entry?.Url))
            Clipboard.SetText(entry.Url);
    }

    private void DeleteHistoryFile_Click(object sender, RoutedEventArgs e)
    {
        var entry = GetHistoryEntryFromContextMenu(sender) ?? GetSelectedHistoryEntry();
        if (entry is null || string.IsNullOrWhiteSpace(entry.FilePath) || !File.Exists(entry.FilePath))
            return;

        var result = MessageBox.Show(this,
            $"Permanently delete this file from your computer?\n\n{entry.FilePath}\n\nThis cannot be undone. The history entry will remain.",
            "Delete downloaded file", MessageBoxButton.YesNo, MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes)
            return;

        try
        {
            File.Delete(entry.FilePath);
            (DataContext as MainViewModel)?.RefreshHistoryFileInformation();
            MessageBox.Show(this, "The downloaded file was deleted. Its history entry has been kept.",
                "Media Downloader", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception exception) { ShowHistoryActionError("delete the downloaded file", exception); }
    }

    private async void RemoveHistoryEntry_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: DownloadHistoryEntry entry })
            return;

        var result = MessageBox.Show(this,
            $"Remove “{entry.Title}” from download history?\\n\\nThe downloaded file on your computer will not be deleted.",
            "Remove history entry", MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        if (DataContext is MainViewModel viewModel)
            await viewModel.RemoveHistoryEntryAsync(entry);
    }

    private async void ClearDownloadHistory_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || viewModel.DownloadHistory.Count == 0)
            return;

        var result = MessageBox.Show(this,
            $"Clear all {viewModel.DownloadHistory.Count} download history entries?\\n\\nThis will not delete any downloaded files.",
            "Clear download history", MessageBoxButton.YesNo, MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes)
            return;

        await viewModel.ClearHistoryAsync();
    }

    private void OpenSavedFileLocation_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string filePath } ||
            string.IsNullOrWhiteSpace(filePath))
            return;

        try
        {
            var fullPath = Path.GetFullPath(filePath);
            if (File.Exists(fullPath))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,{(char)34}{fullPath}{(char)34}")
                {
                    UseShellExecute = true
                });
                return;
            }

            var folder = Directory.Exists(fullPath)
                ? fullPath
                : Path.GetDirectoryName(fullPath);

            if (!string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"")
                {
                    UseShellExecute = true
                });
            else
                MessageBox.Show(this, "The saved file location could not be found.", "Media Downloader",
                    MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception exception)
        {
            ShowHistoryActionError("open the saved file location", exception);
        }
    }

    private void ShowHistoryActionError(string action, Exception exception) =>
        MessageBox.Show(this, $"Could not {action}.\n\n{exception.Message}",
            "Media Downloader", MessageBoxButton.OK, MessageBoxImage.Warning);
}