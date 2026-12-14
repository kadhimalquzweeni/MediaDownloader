# Media Downloader

A Windows desktop media downloader built with C# and WPF on .NET 10. The application uses [yt-dlp](https://github.com/yt-dlp/yt-dlp) for media extraction and downloading, and FFmpeg when separate video and audio streams need to be combined.

## Requirements

- Windows 10 or later
- .NET 10 Desktop Runtime (for framework-dependent builds)
- yt-dlp (required)
- FFmpeg (required for video downloads that use separate video and audio streams)

## yt-dlp setup

The application looks for yt-dlp in this order:

1. `tools/yt-dlp.exe` in the application's output directory.
2. `yt-dlp.exe` beside the application executable.
3. `yt-dlp.exe` on the system `PATH`.

Download the current Windows executable from the official [yt-dlp releases](https://github.com/yt-dlp/yt-dlp/releases) and place it in `MediaDownloader/tools/yt-dlp.exe`. The executable is copied to build and publish output automatically and is intentionally not committed to this repository.

## FFmpeg setup

For video downloads requiring stream merging, place `ffmpeg.exe` in `MediaDownloader/tools/ffmpeg.exe`, beside the application executable, or add it to the system `PATH`. Media Downloader passes its location to yt-dlp and requests an MP4 output container. FFmpeg is not needed for direct audio-only downloads or source formats that already contain both audio and video.

Download FFmpeg from a trusted Windows build provider. The FFmpeg executable is intentionally not committed to this repository.

## Supported downloads

- Video-only streams are combined with the best available audio stream and saved as MP4.
- Combined audio/video formats can be downloaded directly; MP4 is requested for merged streams.
- Audio-only formats are downloaded directly in the format supplied by the source, without audio conversion.

If FFmpeg is missing when a selected format requires merging, the download fails with a clear setup message rather than silently producing a silent video.

## Features

- WPF desktop interface using MVVM and CommunityToolkit.Mvvm.
- yt-dlp executable discovery and asynchronous media/format inspection.
- Format list labels Video and Audio formats and displays resolution, extension, frame rate, audio bitrate and available file size.
- Video-only formats are selectable and paired with the best available audio during download.
- MP4 container requested when separate video and audio streams are merged.
- Audio-only formats downloaded directly without conversion.
- Download queue with sequential processing of multiple jobs.
- yt-dlp retries temporary network, extractor, fragment and file-access failures.
- Live progress percentage, transfer speed and ETA.
- Per-download cancellation, manual retry and removal.
- Configurable, persisted output directory.
- Completed downloads are checked against the reported output file path before being marked successful.
- Persistent download history (last 500 completed downloads).
- Local diagnostic logs and an in-app yt-dlp version check.
- Structured error reporting and process-tree cancellation.
- Windows GitHub Actions build workflow.

## Development

Open `MediaDownloader.slnx` in Visual Studio 2026 with the .NET 10 SDK installed. Build with **Ctrl+Shift+B** and run with **F5**.

The default download directory is the current user's Videos folder under `MediaDownloader`. Settings and download history are stored in the user's local application data directory.
