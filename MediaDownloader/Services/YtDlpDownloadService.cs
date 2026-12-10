using System.IO;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using MediaDownloader.Models;

namespace MediaDownloader.Services;

/// <summary>Executes yt-dlp downloads and translates its progress output into application events.</summary>
public sealed class YtDlpDownloadService
{
    private readonly YtDlpService _ytDlpService;
    private readonly FfmpegService _ffmpegService;

    public YtDlpDownloadService(YtDlpService ytDlpService, FfmpegService ffmpegService)
    {
        _ytDlpService = ytDlpService;
        _ffmpegService = ffmpegService;
    }

    public async Task<string?> DownloadAsync(
        DownloadRequest request,
        IProgress<DownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(request.Url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("Enter a valid HTTP or HTTPS media URL.", nameof(request));

        if (string.IsNullOrWhiteSpace(request.FormatSelector))
            throw new ArgumentException("Choose a media format before downloading.", nameof(request));

        Directory.CreateDirectory(request.OutputDirectory);

        if (!_ytDlpService.TryGetExecutablePath(out var executablePath) || executablePath is null)
            throw new YtDlpException("yt-dlp was not found. Place yt-dlp.exe in the application's tools folder or add it to PATH.");

        var hasFfmpeg = _ffmpegService.TryGetFfmpegPath(out var ffmpegPath);
        if (DownloadFormatSelector.RequiresFfmpeg(request.FormatSelector) && !hasFfmpeg)
            throw new YtDlpException("This format needs FFmpeg to combine separate video and audio streams. Install FFmpeg, add it to PATH, or place it in the application's tools/ffmpeg folder.");

        var startInfo = new ProcessStartInfo
        {
            FileName = executablePath,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = request.OutputDirectory
        };

        var arguments = new List<string>
        {
            "--newline",
            "--no-warnings",
            "--no-playlist",
            "--progress",
            "--progress-template",
            "download:MD_PROGRESS:%(progress._percent_str)s|%(progress._speed_str)s|%(progress._eta_str)s",
            "--print",
            "after_move:MD_FILE:%(filepath)s",
            "--format",
            request.FormatSelector,
            "--paths",
            request.OutputDirectory,
            "--output",
            "%(title).200B [%(id)s].%(ext)s"
        };

        if (hasFfmpeg && ffmpegPath is not null)
        {
            arguments.Add("--ffmpeg-location");
            arguments.Add(ffmpegPath);
        }

        arguments.Add(uri.AbsoluteUri);
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        using var process = new Process { StartInfo = startInfo };

        try
        {
            if (!process.Start())
                throw new YtDlpException("Windows could not start the yt-dlp process.");
        }
        catch (Win32Exception exception)
        {
            throw new YtDlpException($"Could not start yt-dlp: {exception.Message}");
        }

        string? outputPath = null;
        var errorLines = new List<string>();

        var stdoutTask = Task.Run(async () =>
        {
            while (await process.StandardOutput.ReadLineAsync() is { } line)
            {
                if (line.StartsWith("MD_FILE:", StringComparison.Ordinal))
                    outputPath = line["MD_FILE:".Length..].Trim();
            }
        }, CancellationToken.None);

        var stderrTask = Task.Run(async () =>
        {
            while (await process.StandardError.ReadLineAsync() is { } line)
            {
                if (line.StartsWith("MD_PROGRESS:", StringComparison.Ordinal))
                {
                    var values = line["MD_PROGRESS:".Length..].Split('|');
                    if (values.Length >= 3)
                    {
                        var percentText = values[0].Replace("%", string.Empty, StringComparison.Ordinal).Trim();
                        double? percentage = double.TryParse(percentText, NumberStyles.Float,
                            CultureInfo.InvariantCulture, out var parsed) ? parsed : null;
                        progress?.Report(new DownloadProgress(percentage, Clean(values[1]), Clean(values[2])));
                    }
                }
                else if (!string.IsNullOrWhiteSpace(line))
                {
                    errorLines.Add(line);
                }
            }
        }, CancellationToken.None);

        try
        {
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            try
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException) { }
            catch (Win32Exception) { }

            await process.WaitForExitAsync(CancellationToken.None);
            await Task.WhenAll(stdoutTask, stderrTask);
            throw;
        }

        await Task.WhenAll(stdoutTask, stderrTask);

        if (process.ExitCode != 0)
        {
            var details = errorLines.Count == 0
                ? "yt-dlp exited without providing an error description."
                : string.Join(Environment.NewLine, errorLines.TakeLast(12));

            throw new YtDlpException(
                $"yt-dlp failed with exit code {process.ExitCode}: {details}",
                process.ExitCode,
                string.Join(Environment.NewLine, errorLines));
        }

        progress?.Report(new DownloadProgress(100, "—", "00:00", outputPath));
        return outputPath;
    }

    private static string Clean(string value) =>
        string.IsNullOrWhiteSpace(value) || value.Equals("NA", StringComparison.OrdinalIgnoreCase)
            ? "—"
            : value.Trim();
}
