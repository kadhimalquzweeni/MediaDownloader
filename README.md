# MediaDownloader

A Windows desktop media downloader built with C# and WPF on .NET 10. The application uses [yt-dlp](https://github.com/yt-dlp/yt-dlp) for media extraction.

## Requirements

- Windows 10 or later
- .NET 10 Desktop Runtime (for framework-dependent builds)
- yt-dlp for media extraction
- FFmpeg for merging separate audio/video streams and post-processing (needed by later download features)

## yt-dlp setup

The application looks for yt-dlp in this order:

1. `tools/yt-dlp.exe` in the application's output directory.
2. `yt-dlp.exe` beside the application executable.
3. `yt-dlp.exe` on the system `PATH`.

Download the current Windows executable from the official [yt-dlp releases](https://github.com/yt-dlp/yt-dlp/releases) and place it in `MediaDownloader/tools/yt-dlp.exe` in the repository. The project copies files from this directory to the build and publish output automatically. The executable is intentionally not committed to this repository; users should obtain it from the official project.

FFmpeg will also be required for merged formats and post-processing. It will be detected/configured as part of the download implementation.

## Current implementation

- WPF application foundation using MVVM and CommunityToolkit.Mvvm.
- yt-dlp executable discovery.
- Asynchronous yt-dlp version checks.
- Asynchronous media metadata and format extraction using yt-dlp JSON output.
- Cancellation support and process-tree termination.
- Structured errors including yt-dlp's exit code and standard error output.
- A WPF screen for entering a URL, inspecting media, viewing metadata, and selecting an available format.

## Development

Open `MediaDownloader.slnx` in Visual Studio 2026 with the .NET 10 SDK installed. Build with **Ctrl+Shift+B** and run with **F5**.

The application can currently inspect supported URLs and display available formats. The download queue, file-download workflow, progress reporting, and settings are still to come.
