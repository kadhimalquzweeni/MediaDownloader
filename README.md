# MediaDownloader

A Windows desktop media downloader built with C# and WPF on .NET 10. The application uses [yt-dlp](https://github.com/yt-dlp/yt-dlp) for media extraction and downloading.

## Requirements

- Windows 10 or later
- .NET 10 Desktop Runtime (for framework-dependent builds)
- yt-dlp (required)

FFmpeg is not required or used. MediaDownloader offers video formats that already contain both video and audio (including native MP4 formats when the source provides them), plus audio-only formats downloaded directly in their original format.

## yt-dlp setup

The application looks for yt-dlp in this order:

1. `tools/yt-dlp.exe` in the application's output directory.
2. `yt-dlp.exe` beside the application executable.
3. `yt-dlp.exe` on the system `PATH`.

Download the current Windows executable from the official [yt-dlp releases](https://github.com/yt-dlp/yt-dlp/releases) and place it in `MediaDownloader/tools/yt-dlp.exe`. The executable is copied to build and publish output automatically and is intentionally not committed to this repository.

## Supported downloads

- Video formats where audio and video are already combined in one format. Native MP4 formats are preferred in the list when available; other source formats remain selectable.
- Audio-only formats downloaded directly in the format supplied by the source.

Video-only streams are excluded from the format list. The application does not merge separate video and audio streams or convert files between containers/codecs. MP4 is available only when the source provides a compatible combined MP4 format; FFmpeg post-processing is not used.

## Features

- WPF desktop interface using MVVM and CommunityToolkit.Mvvm.
- yt-dlp executable discovery and asynchronous media/format inspection.
- Format list labels Video and Audio formats and displays resolution, extension, frame rate, audio bitrate and available file size.
- Prefers the highest-resolution combined video format, then higher-bitrate audio formats.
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
