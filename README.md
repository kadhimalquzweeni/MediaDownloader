# Media Downloader

A Windows desktop media downloader built with C# and WPF on .NET 10. The Windows release installer bundles the self-contained application, yt-dlp and a static FFmpeg build, so users do not need to install those components separately.

## Requirements

- Windows 10 or later (64-bit)
- Internet connection for inspecting and downloading online media

The release installer includes the .NET runtime and both media tools. No separate .NET, yt-dlp or FFmpeg installation is required.

## Installing

Download **Media Downloader Setup.exe** from the GitHub Releases page and run it. The installer lets you choose the installation directory, creates a Start Menu shortcut and offers an optional desktop shortcut.

The portable ZIP release is also available for users who do not want to run an installer. It includes the same application and bundled tools.

## Bundled tools and updates

The release workflow downloads and verifies:

- yt-dlp from the official [yt-dlp GitHub releases](https://github.com/yt-dlp/yt-dlp/releases).
- FFmpeg from [BtbN FFmpeg Builds](https://github.com/BtbN/FFmpeg-Builds), using the static win64 GPL build rather than the shared build.

Both executables are included in the application's \`tools\` folder. Third-party licence texts and notices are included alongside them.

When users update either engine through Settings, the updated executable is stored in:

\`%LOCALAPPDATA%\\MediaDownloader\\tools\`

Per-user updates take precedence over the bundled versions. This keeps engine updates working even when Media Downloader is installed in the protected Program Files directory.

## Supported downloads

- Video-only streams are combined with the best available audio and saved as MP4.
- Combined audio/video formats can be downloaded directly; MP4 is requested for merged streams.
- Audio-only formats are downloaded directly in the format supplied by the source, without audio conversion.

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
- Windows GitHub Actions build, tool bundling and Inno Setup installer packaging.

## Development

Open \`MediaDownloader.slnx\` in Visual Studio 2026 with the .NET 10 SDK installed. Build with **Ctrl+Shift+B** and run with **F5**.

To prepare the bundled tools for a local publish, run \`.github/scripts/Prepare-PackagedTools.ps1\` in PowerShell. Install Inno Setup 6 to compile \`installer/MediaDownloader.iss\`. The automated release workflow performs these steps for Windows x64.

The default download directory is the current user's Videos folder under \`MediaDownloader\`. Settings and download history are stored in the user's local application data directory.