using System.IO;

namespace MediaDownloader.Models;

public sealed record DownloadHistoryEntry(
    string Title,
    string Url,
    string FormatId,
    string? FilePath,
    DateTimeOffset CompletedAt)
{
    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mkv", ".webm", ".mov", ".avi", ".m4v", ".flv", ".wmv"
    };

    private static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp3", ".m4a", ".aac", ".wav", ".flac", ".opus", ".ogg", ".wma"
    };

    public HistoryDateGroup DateGroup
    {
        get
        {
            var completedDate = CompletedAt.LocalDateTime.Date;
            var today = DateTime.Today;
            if (completedDate == today) return new HistoryDateGroup(0, "Today");
            if (completedDate == today.AddDays(-1)) return new HistoryDateGroup(1, "Yesterday");

            var startOfWeek = today.AddDays(-((7 + (int)today.DayOfWeek - (int)DayOfWeek.Monday) % 7));
            if (completedDate >= startOfWeek) return new HistoryDateGroup(2, "This week");
            if (completedDate.Year == today.Year && completedDate.Month == today.Month)
                return new HistoryDateGroup(3, "This month");

            return new HistoryDateGroup(4, "Earlier");
        }
    }

    public bool FileExists => !string.IsNullOrWhiteSpace(FilePath) &&
                              (File.Exists(FilePath) || Directory.Exists(FilePath));

    public string FileTypeDisplay
    {
        get
        {
            var extension = GetExtension();
            if (VideoExtensions.Contains(extension)) return "Video";
            if (AudioExtensions.Contains(extension)) return "Audio";
            return string.IsNullOrWhiteSpace(extension) ? "Unknown" : extension.TrimStart('.').ToUpperInvariant();
        }
    }

    public string FileSizeDisplay
    {
        get
        {
            if (string.IsNullOrWhiteSpace(FilePath) || !File.Exists(FilePath))
                return "—";

            try
            {
                var bytes = new FileInfo(FilePath).Length;
                string[] units = ["B", "KB", "MB", "GB", "TB"];
                double size = bytes;
                var unit = 0;
                while (size >= 1024 && unit < units.Length - 1)
                {
                    size /= 1024;
                    unit++;
                }

                return $"{size:0.#} {units[unit]}";
            }
            catch (IOException) { return "—"; }
            catch (UnauthorizedAccessException) { return "—"; }
        }
    }

    public string AvailabilityDisplay => FileExists ? "Available" : "Missing";

    private string GetExtension()
    {
        if (string.IsNullOrWhiteSpace(FilePath))
            return string.Empty;

        try { return Path.GetExtension(FilePath); }
        catch (ArgumentException) { return string.Empty; }
    }
}


public sealed record HistoryDateGroup(int Order, string Label) : IComparable<HistoryDateGroup>
{
    public int CompareTo(HistoryDateGroup? other) =>
        other is null ? 1 : Order.CompareTo(other.Order);

    public override string ToString() => Label;
}
