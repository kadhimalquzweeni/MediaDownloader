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
            var entries = Load().ToList();
            entries.Insert(0, entry);
            if (entries.Count > 500)
                entries.RemoveRange(500, entries.Count - 500);

            await SaveAsync(entries);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task RemoveAsync(DownloadHistoryEntry entry)
    {
        await _gate.WaitAsync();
        try
        {
            var entries = Load().ToList();
            var index = entries.FindIndex(candidate => candidate == entry);
            if (index >= 0)
            {
                entries.RemoveAt(index);
                await SaveAsync(entries);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ClearAsync()
    {
        await _gate.WaitAsync();
        try
        {
            await SaveAsync([]);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task SaveAsync(IReadOnlyList<DownloadHistoryEntry> entries)
    {
        var directory = Path.GetDirectoryName(_historyPath)!;
        Directory.CreateDirectory(directory);
        var json = JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(_historyPath, json);
    }
}
