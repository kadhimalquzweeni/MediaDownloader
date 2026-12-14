using System.IO;
using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using MediaDownloader.Models;

namespace MediaDownloader.Services;

/// <summary>
/// Runs yt-dlp as an external process. Packaged tools are used by default, while
/// per-user updates take precedence so they remain writable under Program Files.
/// </summary>
public sealed class YtDlpService
{
    private readonly string? _configuredExecutablePath;

    public YtDlpService(string? executablePath = null)
    {
        _configuredExecutablePath = string.IsNullOrWhiteSpace(executablePath)
            ? null
            : Path.GetFullPath(executablePath);
    }

    public bool TryGetExecutablePath(out string? executablePath)
    {
        if (_configuredExecutablePath is not null)
        {
            executablePath = File.Exists(_configuredExecutablePath)
                ? _configuredExecutablePath
                : null;
            return executablePath is not null;
        }

        var userToolsDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MediaDownloader",
            "tools");
        var applicationToolsDirectory = Path.Combine(AppContext.BaseDirectory, "tools");
        var executableName = OperatingSystem.IsWindows() ? "yt-dlp.exe" : "yt-dlp";
        var localCandidates = new[]
        {
            Path.Combine(userToolsDirectory, executableName),
            Path.Combine(applicationToolsDirectory, executableName),
            Path.Combine(AppContext.BaseDirectory, executableName)
        };

        foreach (var candidate in localCandidates)
        {
            if (File.Exists(candidate))
            {
                executablePath = candidate;
                return true;
            }
        }

        var pathValue = Environment.GetEnvironmentVariable("PATH");
        if (!string.IsNullOrWhiteSpace(pathValue))
        {
            foreach (var directory in pathValue.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                var fullPath = Path.Combine(directory.Trim(), executableName);
                if (File.Exists(fullPath))
                {
                    executablePath = fullPath;
                    return true;
                }
            }
        }

        executablePath = null;
        return false;
    }

    public async Task<string> GetVersionAsync(CancellationToken cancellationToken = default)
    {
        var result = await RunAsync(["--version"], cancellationToken);
        return result.StandardOutput.Trim();
    }

    public async Task<MediaMetadata> GetMediaInfoAsync(
        string url,
        CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("Enter a valid HTTP or HTTPS media URL.", nameof(url));
        }

        var result = await RunAsync(
            ["--dump-single-json", "--no-warnings", "--no-progress", "--no-playlist", "--skip-download", uri.AbsoluteUri],
            cancellationToken);

        try
        {
            using var document = JsonDocument.Parse(result.StandardOutput);
            return ParseMetadata(document.RootElement, uri.AbsoluteUri);
        }
        catch (JsonException exception)
        {
            throw new YtDlpException(
                $"yt-dlp returned media information that could not be read: {exception.Message}",
                result.ExitCode,
                result.StandardError);
        }
    }

    private async Task<ProcessResult> RunAsync(
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!TryGetExecutablePath(out var executablePath) || executablePath is null)
        {
            throw new YtDlpException(
                "yt-dlp was not found. Place yt-dlp.exe in the application's tools folder or add it to PATH.");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = executablePath,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = AppContext.BaseDirectory
        };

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

        var standardOutputTask = process.StandardOutput.ReadToEndAsync();
        var standardErrorTask = process.StandardError.ReadToEndAsync();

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
            catch (InvalidOperationException)
            {
                // The process exited between the check and the kill.
            }

            await process.WaitForExitAsync(CancellationToken.None);
            throw;
        }

        var standardOutput = await standardOutputTask;
        var standardError = await standardErrorTask;

        if (process.ExitCode != 0)
        {
            var details = string.IsNullOrWhiteSpace(standardError)
                ? "yt-dlp exited without providing an error description."
                : standardError.Trim();

            throw new YtDlpException(
                $"yt-dlp failed with exit code {process.ExitCode}: {details}",
                process.ExitCode,
                standardError);
        }

        return new ProcessResult(process.ExitCode, standardOutput, standardError);
    }

    private static MediaMetadata ParseMetadata(JsonElement root, string requestedUrl)
    {
        var formats = new List<MediaFormat>();

        if (TryGetArray(root, "formats", out var formatArray))
        {
            foreach (var item in formatArray.EnumerateArray())
            {
                var formatId = GetString(item, "format_id");
                if (string.IsNullOrWhiteSpace(formatId))
                    continue;

                formats.Add(new MediaFormat
                {
                    FormatId = formatId,
                    Extension = GetString(item, "ext"),
                    Resolution = GetString(item, "resolution") ?? GetResolution(item),
                    Height = GetInt32(item, "height"),
                    FormatNote = GetString(item, "format_note"),
                    VideoCodec = GetString(item, "vcodec"),
                    AudioCodec = GetString(item, "acodec"),
                    FileSizeBytes = GetInt64(item, "filesize") ?? GetInt64(item, "filesize_approx"),
                    FramesPerSecond = GetDouble(item, "fps"),
                    BitrateKbps = GetInt32(item, "tbr")
                });
            }
        }

        var id = GetString(root, "id") ?? requestedUrl;
        var title = GetString(root, "title") ?? "Untitled media";

        return new MediaMetadata
        {
            Id = id,
            Title = title,
            Description = GetString(root, "description"),
            ThumbnailUrl = GetString(root, "thumbnail"),
            Uploader = GetString(root, "uploader") ?? GetString(root, "channel"),
            Extractor = GetString(root, "extractor_key") ?? GetString(root, "extractor"),
            WebpageUrl = GetString(root, "webpage_url") ?? requestedUrl,
            DurationSeconds = GetDouble(root, "duration"),
            Formats = formats
                .Where(format => format.HasVideo || format.IsAudioOnly)
                .OrderByDescending(format => format.HasVideo)
                .ThenByDescending(format => format.IsCombinedVideo)
                .ThenByDescending(format => format.HasVideo &&
                    string.Equals(format.Extension, "mp4", StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(format => format.Height ?? 0)
                .ThenByDescending(format => format.BitrateKbps ?? 0)
                .ThenByDescending(format => format.FileSizeBytes ?? 0)
                .ToArray()
        };
    }

    private static string? GetResolution(JsonElement element)
    {
        var height = GetInt32(element, "height");
        if (height is null)
            return null;

        return $"{height}p";
    }

    private static string? GetString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value) ||
            value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return null;

        return value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : value.ToString();
    }

    private static int? GetInt32(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
            return null;

        return value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number)
            ? number
            : null;
    }

    private static long? GetInt64(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
            return null;

        return value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number)
            ? number
            : null;
    }

    private static double? GetDouble(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
            return null;

        return value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number)
            ? number
            : null;
    }

    private static bool TryGetArray(JsonElement element, string propertyName, out JsonElement array)
    {
        if (element.TryGetProperty(propertyName, out array) &&
            array.ValueKind == JsonValueKind.Array)
            return true;

        array = default;
        return false;
    }

    private sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError);
}