using System.IO;
namespace MediaDownloader.Models;

public sealed record AppSettings
{
    public string OutputDirectory { get; init; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "MediaDownloader");
}
