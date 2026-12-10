# MediaDownloader

A Windows desktop media downloader built with C# and WPF on .NET 10. The application uses [yt-dlp](https://github.com/yt-dlp/yt-dlp) for media extraction and downloading.

## Requirements

- Windows 10 or later
- .NET 10 Desktop Runtime (for framework-dependent builds)
- yt-dlp (required)
- FFmpeg (recommended for merging separate audio/video streams and post-processing)

## yt-dlp setup

The application looks for yt-dlp in this order:

1. `tools/yt-dlp.exe` in the application's output directory.
2. `yt-dlp.exe` beside the application executable.
3. `yt-dlp.exe` on the system `PATH`.

Download the current Windows executable from the official [yt-dlp releases](https://github.com/yt-dlp/yt-dlp/releases) and place it in `MediaDownloader/tools/yt-dlp.exe` in the repository. The project copies files from this directory to build and publish output automatically. The executable is intentionally not committed to this repository.

FFmpeg is needed when yt-dlp must merge separate video and audio streams. Install FFmpeg and ensure `ffmpeg.exe` and `ffprobe.exe` are available on `PATH`, or place them alongside yt-dlp.

## Current implementation

- WPF application using MVVM and CommunityToolkit.Mvvm.
- yt-dlp executable discovery and metadata/format inspection.
- Download queue with sequential processing of multiple jobs.
- Format selection, including automatic best-audio pairing for video-only formats.
- Live progress percentage, transfer speed and ETA.
- Per-item cancellation, retry and removal.
- Configurable output directory.
- Structured error reporting and process-tree cancellation.
- Windows GitHub Actions build workflow.

## Development

Open `MediaDownloader.slnx` in Visual Studio 2026 with the .NET 10 SDK installed. Build with **Ctrl+Shift+B** and run with **F5**.

The default download directory is the current user's Videos folder under `MediaDownloader`. The folder can be changed in the application before adding a job to the queue.
