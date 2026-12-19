# Media Downloader

[![Build](https://github.com/kadhimalquzweeni/MediaDownloader/actions/workflows/build.yml/badge.svg?branch=master)](https://github.com/kadhimalquzweeni/MediaDownloader/actions/workflows/build.yml)
[![Latest Release](https://img.shields.io/github/v/release/kadhimalquzweeni/MediaDownloader?display_name=tag&label=release)](https://github.com/kadhimalquzweeni/MediaDownloader/releases)

A Windows desktop application for downloading online video and audio, built with C#, WPF and .NET 10.

## UI Preview
<img width="1920" height="1016" alt="749655812-83e7cd12-09fd-453e-accc-bda68bf012a3-Edited" src="https://github.com/user-attachments/assets/37727fb5-0885-4ccb-b452-b609f66a002e" />
<img width="1920" height="1016" alt="749655964-b48dc4db-1216-4695-93b9-8f54bb790ddf-Edited" src="https://github.com/user-attachments/assets/c2c65735-8228-422b-a49d-c6cf3f40109a" />
<img width="1920" height="1016" alt="749656165-7aa10287-e48d-4999-97b1-84738249fab5-Edited" src="https://github.com/user-attachments/assets/6f04b37a-b8dd-4c1e-8e1e-dafed0732e06" />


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

## Third-party software

Media Downloader uses yt-dlp and FFmpeg. Their licence texts and third-party notices are distributed with the packaged application. Please review the terms and conditions of the websites and services you access, and only download content you are authorised to use.
