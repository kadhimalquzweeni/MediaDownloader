using System.IO;
namespace MediaDownloader.Services;

/// <summary>Locates FFmpeg and FFprobe without bundling third-party executables.</summary>
public sealed class FfmpegService
{
    public bool TryGetFfmpegPath(out string? executablePath)
    {
        var name = OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg";
        var candidates = OperatingSystem.IsWindows()
            ? new[] { "tools/ffmpeg/ffmpeg.exe", "tools/ffmpeg.exe", "ffmpeg.exe" }
            : new[] { "tools/ffmpeg/ffmpeg", "tools/ffmpeg", "ffmpeg" };

        foreach (var candidate in candidates)
        {
            var path = Path.Combine(AppContext.BaseDirectory, candidate);
            if (File.Exists(path))
            {
                executablePath = path;
                return true;
            }
        }

        var pathValue = Environment.GetEnvironmentVariable("PATH");
        if (!string.IsNullOrWhiteSpace(pathValue))
        {
            foreach (var directory in pathValue.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                var path = Path.Combine(directory.Trim(), name);
                if (File.Exists(path))
                {
                    executablePath = path;
                    return true;
                }
            }
        }

        executablePath = null;
        return false;
    }
}
