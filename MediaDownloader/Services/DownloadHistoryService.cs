using System.IO;
using System.Text.Json;
using MediaDownloader.Models;

namespace MediaDownloader.Services;

public sealed class DownloadHistoryService
{
    private readonly string _historyPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MediaDownloader",
        "history.json");
    private readonly SemaphoreSlim _gate = new(1, 1);

    public IReadOnlyList<DownloadHistoryEntry> Load()
    {
        try
        {
            if (File.Exists(_historyPath))
                return JsonSerializer.Deserialize<List<DownloadHistoryEntry>>(File.ReadAllText(_historyPath))
                    ?? [];
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (JsonException) { }

        return [];
    }

    public async Task AddAsync(DownloadHistoryEntry entry)
    {
        await _gate.WaitAsync();
        try
        {
            var directory = Path.GetDirectoryName(_historyPath)!;
            Directory.CreateDirectory(directory);
            var entries = Load().ToList();
            entries.Insert(0, entry);
            if (entries.Count > 500)
                entries.RemoveRange(500, entries.Count - 500);

            var json = JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(_historyPath, json);
        }
        finally
        {
            _gate.Release();
        }
    }
}
