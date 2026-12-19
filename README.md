# Media Downloader

[![Build](https://github.com/kadhimalquzweeni/MediaDownloader/actions/workflows/build.yml/badge.svg?branch=master)](https://github.com/kadhimalquzweeni/MediaDownloader/actions/workflows/build.yml)
[![Latest Release](https://img.shields.io/github/v/release/kadhimalquzweeni/MediaDownloader?display_name=tag&label=release)](https://github.com/kadhimalquzweeni/MediaDownloader/releases)

A Windows desktop application for downloading online video and audio, built with C#, WPF and .NET 10.

## UI Preview

Screenshots will be added here.

<!--
Add screenshots after uploading them to the repository, for example:

![Home](docs/screenshots/home.png)
![Downloads](docs/screenshots/downloads.png)
![History](docs/screenshots/history.png)
-->

## Features

- Inspect supported media links before downloading.
- Browse available video and audio formats, including resolution, frame rate, bitrate, extension and file size where available.
- Download video-only streams with the best available audio merged into an MP4 container.
- Download combined audio/video formats directly.
- Download audio-only formats without re-encoding.
- Queue multiple downloads for sequential processing.
- View live download progress, transfer speed and estimated time remaining.
- Cancel, retry or remove individual queued downloads.
- Choose and persist a download destination.
- Browse completed downloads in persistent history.
- Remove individual history entries or clear history without deleting the downloaded media files.
- Check the installed yt-dlp version and update the download tools from Settings.
- Keep diagnostic logs and structured error details for troubleshooting.

## Download

Visit the [GitHub Releases](https://github.com/kadhimalquzweeni/MediaDownloader/releases) page to download the latest version.

Each release is intended to include two Windows x64 downloads:

| Download | Description |
| --- | --- |
| **Media Downloader Setup.exe** | Recommended. Installs the application, lets you choose an installation folder, and creates Start Menu and optional desktop shortcuts. |
| **Media-Downloader-win-x64.zip** | Portable package. Extract it to a folder and run `Media Downloader.exe`. |

## Installation

### Installer

1. Download **Media Downloader Setup.exe** from the latest GitHub release.
2. Run the installer.
3. Choose the installation folder.
4. Complete setup and launch Media Downloader from the Start Menu or desktop shortcut.

### Portable version

1. Download and extract **Media-Downloader-win-x64.zip**.
2. Open the extracted folder.
3. Run `Media Downloader.exe`.

The release packages are self-contained and include the .NET runtime, yt-dlp and FFmpeg. You do not need to install these separately.

> **Note:** The Windows installer is currently unsigned. Windows may display a SmartScreen or unknown-publisher warning.

## Requirements

- Windows 10 or later (64-bit).
- Internet connection to inspect and download online media.

## Bundled tools and updates

The release workflow downloads and verifies:

- [yt-dlp](https://github.com/yt-dlp/yt-dlp/releases), from its official GitHub releases.
- [FFmpeg](https://github.com/BtbN/FFmpeg-Builds), using a static Windows x64 GPL build.

The tools and their third-party licence notices are included with the release. When either tool is updated through the application, the updated executable is stored under:

`%LOCALAPPDATA%\MediaDownloader\tools`

Per-user updates take precedence over the bundled versions. This allows updates to work when the application is installed in a protected folder such as Program Files.

## Data and file locations

- **Downloads:** By default, files are saved under the current user's Videos folder in `MediaDownloader`. The destination can be changed in the application.
- **Settings and history:** Stored in the current user's Local Application Data directory.
- **History removal:** Removing an entry from history does not delete the downloaded file.

## Development

### Requirements

- Visual Studio 2026.
- .NET 10 SDK.
- Windows 10 or later.

### Build and run

1. Clone the repository.
2. Open `MediaDownloader.slnx` in Visual Studio.
3. Restore NuGet packages.
4. Build with **Ctrl+Shift+B**.
5. Run with **F5**.

To prepare the bundled tools for a local packaged build, run `.github/scripts/Prepare-PackagedTools.ps1` in PowerShell. Install Inno Setup 6 to compile `installer/MediaDownloader.iss`.

The GitHub Actions workflow restores, builds and tests the solution, prepares the bundled tools, publishes the self-contained Windows x64 application and compiles the installer. Pushing a version tag beginning with `v` triggers the release workflow, which creates a GitHub Release with the installer and portable ZIP.

## Third-party software

Media Downloader uses yt-dlp and FFmpeg. Their licence texts and third-party notices are distributed with the packaged application. Please review the terms and conditions of the websites and services you access, and only download content you are authorised to use.
