using System.IO;

namespace MediaDownloader.Services;

/// <summary>Writes lightweight diagnostic logs to the user's local application data folder.</summary>
public sealed class AppLogService
{
    private readonly string _logDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MediaDownloader",
        "logs");
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task WriteAsync(string level, string message, Exception? exception = null)
    {
        await _gate.WaitAsync();
        try
        {
            Directory.CreateDirectory(_logDirectory);
            var path = Path.Combine(_logDirectory, $"app-{DateTime.Now:yyyyMMdd}.log");
            var line = $"{DateTimeOffset.Now:O} [{level}] {message}";
            if (exception is not null)
                line += $"{Environment.NewLine}{exception}";
            await File.AppendAllTextAsync(path, line + Environment.NewLine);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        finally
        {
            _gate.Release();
        }
    }
}
