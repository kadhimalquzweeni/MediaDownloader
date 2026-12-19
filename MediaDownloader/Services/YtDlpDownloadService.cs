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

    public YtDlpDownloadService(YtDlpService ytDlpService)
    {
        _ytDlpService = ytDlpService;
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

        var requiresMerge = request.FormatSelector.Contains('+');
        var ffmpegPath = requiresMerge ? FindFfmpegPath() : null;
        if (requiresMerge && ffmpegPath is null)
            throw new YtDlpException(
                "FFmpeg is required to combine this video with its audio. Place ffmpeg.exe in the application's tools folder or add it to PATH.");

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
            "--retries", "3",
            "--fragment-retries", "3",
            "--extractor-retries", "2",
            "--file-access-retries", "2",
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

        if (requiresMerge)
        {
            arguments.Add("--ffmpeg-location");
            arguments.Add(ffmpegPath!);
            arguments.Add("--merge-output-format");
            arguments.Add("mp4");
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

        // yt-dlp writes progress-template output to its console stream, which can
        // be stdout or stderr depending on the executable/version/options. Read
        // the tagged progress records from both streams so the UI always receives
        // percentage, speed and ETA updates.
        var progressLock = new object();
        string lastKnownSpeed = "—";
        double? smoothedPercentPerSecond = null;
        double? smoothedEtaSeconds = null;
        long lastEtaTimestamp = 0;
        var progressSamples = new Queue<(long Timestamp, double Percentage)>();

        void ProcessProgressLine(string line)
        {
            const string prefix = "MD_PROGRESS:";
            if (!line.StartsWith(prefix, StringComparison.Ordinal))
                return;

            var values = line[prefix.Length..].Split('|');
            if (values.Length < 3)
                return;

            var percentText = values[0].Replace("%", string.Empty, StringComparison.Ordinal).Trim();
            double? percentage = double.TryParse(percentText, NumberStyles.Float,
                CultureInfo.InvariantCulture, out var parsed) ? Math.Clamp(parsed, 0, 100) : null;

            lock (progressLock)
            {
                var now = Stopwatch.GetTimestamp();
                var reportedSpeed = Clean(values[1]);
                if (reportedSpeed != "—")
                    lastKnownSpeed = reportedSpeed;

                if (percentage is double currentPercentage)
                {
                    // Keep a rolling history of actual percentage movement.
                    // A regression over this window is much less sensitive to
                    // yt-dlp's per-fragment ETA fluctuations than its own ETA.
                    if (progressSamples.Count > 0 &&
                        currentPercentage + 0.05 < progressSamples.Last().Percentage)
                    {
                        progressSamples.Clear();
                        smoothedPercentPerSecond = null;
                        smoothedEtaSeconds = null;
                    }

                    progressSamples.Enqueue((now, currentPercentage));
                    var windowStart = now - (long)(Stopwatch.Frequency * 25);
                    while (progressSamples.Count > 2 && progressSamples.Peek().Timestamp < windowStart)
                        progressSamples.Dequeue();

                    if (progressSamples.Count >= 2)
                    {
                        var first = progressSamples.Peek();
                        var elapsed = Stopwatch.GetElapsedTime(first.Timestamp, now).TotalSeconds;
                        if (elapsed >= 4)
                        {
                            // Least-squares slope across the rolling window.
                            var meanTime = progressSamples.Average(sample =>
                                Stopwatch.GetElapsedTime(first.Timestamp, sample.Timestamp).TotalSeconds);
                            var meanPercent = progressSamples.Average(sample => sample.Percentage);
                            var numerator = 0d;
                            var denominator = 0d;

                            foreach (var sample in progressSamples)
                            {
                                var time = Stopwatch.GetElapsedTime(first.Timestamp, sample.Timestamp).TotalSeconds;
                                numerator += (time - meanTime) * (sample.Percentage - meanPercent);
                                denominator += (time - meanTime) * (time - meanTime);
                            }

                            var measuredRate = denominator > 0 ? numerator / denominator : 0;
                            if (measuredRate > 0.001)
                            {
                                // Smooth the measured rate so brief bursts do not
                                // cause the displayed remaining time to swing.
                                const double rateSmoothing = 0.20;
                                smoothedPercentPerSecond = smoothedPercentPerSecond is double previousRate
                                    ? previousRate + ((measuredRate - previousRate) * rateSmoothing)
                                    : measuredRate;
                            }
                        }
                    }

                    if (smoothedPercentPerSecond is double rate && rate > 0)
                    {
                        var calculatedEta = Math.Max(0, (100 - currentPercentage) / rate);
                        if (smoothedEtaSeconds is null || lastEtaTimestamp == 0)
                        {
                            smoothedEtaSeconds = calculatedEta;
                        }
                        else
                        {
                            var elapsed = Stopwatch.GetElapsedTime(lastEtaTimestamp, now).TotalSeconds;
                            var predictedEta = Math.Max(0, smoothedEtaSeconds.Value - elapsed);
                            const double etaSmoothing = 0.20;
                            smoothedEtaSeconds = predictedEta +
                                ((calculatedEta - predictedEta) * etaSmoothing);
                        }

                        lastEtaTimestamp = now;
                    }
                }
                else if (smoothedEtaSeconds is not null && lastEtaTimestamp != 0)
                {
                    // Keep the last estimate counting down during short periods
                    // where yt-dlp emits a progress line without a percentage.
                    var elapsed = Stopwatch.GetElapsedTime(lastEtaTimestamp, now).TotalSeconds;
                    smoothedEtaSeconds = Math.Max(0, smoothedEtaSeconds.Value - elapsed);
                    lastEtaTimestamp = now;
                }

                var etaText = smoothedEtaSeconds is double seconds
                    ? FormatEta(TimeSpan.FromSeconds(seconds))
                    : "—";

                progress?.Report(new DownloadProgress(percentage, lastKnownSpeed, etaText));
            }
        }

        var stdoutTask = Task.Run(async () =>
        {
            while (await process.StandardOutput.ReadLineAsync() is { } line)
            {
                if (line.StartsWith("MD_FILE:", StringComparison.Ordinal))
                    outputPath = line["MD_FILE:".Length..].Trim();
                else
                    ProcessProgressLine(line);
            }
        }, CancellationToken.None);

        var stderrTask = Task.Run(async () =>
        {
            while (await process.StandardError.ReadLineAsync() is { } line)
            {
                if (line.StartsWith("MD_PROGRESS:", StringComparison.Ordinal))
                    ProcessProgressLine(line);
                else if (!string.IsNullOrWhiteSpace(line))
                    errorLines.Add(line);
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

        if (string.IsNullOrWhiteSpace(outputPath))
            throw new YtDlpException(
                "yt-dlp completed but did not report the saved file path. Check the download log and output folder.");

        // yt-dlp can report a path that differs in its relative/absolute form from
        // the path resolved by the application. Resolve it against the selected
        // output directory, then fall back to the reported filename in that folder.
        var reportedPath = outputPath.Trim().Trim('"');
        var fullOutputPath = Path.GetFullPath(reportedPath, request.OutputDirectory);

        if (!File.Exists(fullOutputPath))
        {
            var reportedFileName = Path.GetFileName(reportedPath);
            if (!string.IsNullOrWhiteSpace(reportedFileName) && Directory.Exists(request.OutputDirectory))
            {
                var matchingFile = Directory
                    .EnumerateFiles(request.OutputDirectory, "*", SearchOption.TopDirectoryOnly)
                    .FirstOrDefault(path => string.Equals(
                        Path.GetFileName(path), reportedFileName, StringComparison.OrdinalIgnoreCase));

                if (matchingFile is not null)
                    fullOutputPath = matchingFile;
            }
        }

        // yt-dlp has exited successfully and emitted its after_move path. Do not
        // turn that successful download into a failure solely because File.Exists
        // cannot see the path (for example, when Windows reports a different path
        // view or the filesystem has not made the entry visible yet). Keep the
        // path reported by yt-dlp so the user can open the saved file from history.
        progress?.Report(new DownloadProgress(100, "—", "00:00", fullOutputPath));
        return fullOutputPath;
    }

    private static string? FindFfmpegPath()
    {
        var executableName = OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg";
        var userToolsDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MediaDownloader",
            "tools");
        var applicationToolsDirectory = Path.Combine(AppContext.BaseDirectory, "tools");
        var localCandidates = new[]
        {
            Path.Combine(userToolsDirectory, executableName),
            Path.Combine(applicationToolsDirectory, executableName),
            Path.Combine(AppContext.BaseDirectory, executableName)
        };

        foreach (var candidate in localCandidates)
        {
            if (File.Exists(candidate))
                return candidate;
        }

        var pathValue = Environment.GetEnvironmentVariable("PATH");
        if (!string.IsNullOrWhiteSpace(pathValue))
        {
            foreach (var directory in pathValue.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                var fullPath = Path.Combine(directory.Trim(), executableName);
                if (File.Exists(fullPath))
                    return fullPath;
            }
        }

        return null;
    }

    private static string FormatEta(TimeSpan eta)
    {
        var totalSeconds = Math.Max(0, (long)Math.Ceiling(eta.TotalSeconds));
        if (totalSeconds >= 86_400)
            return eta.ToString(@"d\.hh\:mm\:ss", CultureInfo.InvariantCulture);
        if (totalSeconds >= 3_600)
            return TimeSpan.FromSeconds(totalSeconds).ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);
        return TimeSpan.FromSeconds(totalSeconds).ToString(@"mm\:ss", CultureInfo.InvariantCulture);
    }

    private static string Clean(string value) =>
        string.IsNullOrWhiteSpace(value) || value.Equals("NA", StringComparison.OrdinalIgnoreCase)
            ? "—"
            : value.Trim();
}