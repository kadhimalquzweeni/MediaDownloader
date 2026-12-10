# MediaDownloader

A Windows desktop media downloader built with C# and WPF on .NET 10. The application uses [yt-dlp](https://github.com/yt-dlp/yt-dlp) for media extraction and downloading.

## Requirements

- Windows 10 or later
- .NET 10 Desktop Runtime (for framework-dependent builds)
- yt-dlp (required)
- FFmpeg (required for merging separate video/audio streams; recommended for post-processing)

## yt-dlp setup

The application looks for yt-dlp in this order:

1. `tools/yt-dlp.exe` in the application's output directory.
2. `yt-dlp.exe` beside the application executable.
3. `yt-dlp.exe` on the system `PATH`.

Download the current Windows executable from the official [yt-dlp releases](https://github.com/yt-dlp/yt-dlp/releases) and place it in `MediaDownloader/tools/yt-dlp.exe`. The executable is copied to build and publish output automatically and is intentionally not committed to this repository.

## FFmpeg setup

The application detects FFmpeg in `tools/ffmpeg/ffmpeg.exe`, `tools/ffmpeg.exe`, or on `PATH`. Place a Windows FFmpeg build in the first location or add its executable directory to PATH. FFmpeg is required when a chosen video format needs a separate audio stream merged into it.

## Features

- WPF desktop interface using MVVM and CommunityToolkit.Mvvm.
- yt-dlp executable discovery and asynchronous media/format inspection.
- Download queue with sequential processing of multiple jobs.
- Format selection, including best-audio pairing for video-only formats.
- Live progress percentage, transfer speed and ETA.
- Per-download cancellation, retry and removal.
- Configurable, persisted output directory.
- FFmpeg detection and automatic hand-off to yt-dlp for merging.
- Persistent download history (last 500 completed downloads).
- Local diagnostic logs and an in-app yt-dlp version check.
- Structured error reporting and process-tree cancellation.
- Windows GitHub Actions build workflow.

## Development

Open `MediaDownloader.slnx` in Visual Studio 2026 with the .NET 10 SDK installed. Build with **Ctrl+Shift+B** and run with **F5**.

The default download directory is the current user's Videos folder under `MediaDownloader`. Settings and download history are stored in the user's local application data directory.
