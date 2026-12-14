$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$repositoryRoot = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$toolsDirectory = Join-Path $repositoryRoot 'MediaDownloader\tools'
$licenseDirectory = Join-Path $toolsDirectory 'licenses'
$tempDirectory = Join-Path $env:TEMP ('MediaDownloader-Packaging-' + [guid]::NewGuid().ToString('N'))

New-Item -ItemType Directory -Force -Path $toolsDirectory, $licenseDirectory, $tempDirectory | Out-Null

try {
    $ytDlpPath = Join-Path $toolsDirectory 'yt-dlp.exe'
    $ffmpegPath = Join-Path $toolsDirectory 'ffmpeg.exe'

    Write-Host 'Downloading the latest official yt-dlp Windows executable...' -ForegroundColor Cyan
    Invoke-WebRequest -Uri 'https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe' -OutFile $ytDlpPath
    if (-not (Test-Path $ytDlpPath) -or (Get-Item $ytDlpPath).Length -lt 1MB) {
        throw 'The yt-dlp download is missing or unexpectedly small.'
    }

    $ytDlpVersion = (& $ytDlpPath --version 2>&1 | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($ytDlpVersion)) {
        throw 'The downloaded yt-dlp executable failed its version check.'
    }
    Write-Host "Verified yt-dlp $ytDlpVersion" -ForegroundColor Green

    Write-Host 'Finding the latest static FFmpeg Windows build...' -ForegroundColor Cyan
    $release = Invoke-RestMethod -Uri 'https://api.github.com/repos/BtbN/FFmpeg-Builds/releases/latest' -Headers @{ 'User-Agent' = 'Media Downloader release packaging' }
    $asset = $release.assets |
        Where-Object { $_.name -match '^ffmpeg-.*-win64-gpl\.zip$' -and $_.name -notmatch '-shared' } |
        Select-Object -First 1

    if (-not $asset) {
        throw 'Could not find a static win64 GPL FFmpeg ZIP in the latest BtbN release.'
    }

    $archivePath = Join-Path $tempDirectory 'ffmpeg.zip'
    Write-Host "Downloading $($asset.name)..." -ForegroundColor Cyan
    Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $archivePath
    if (-not (Test-Path $archivePath) -or (Get-Item $archivePath).Length -lt 1MB) {
        throw 'The FFmpeg archive is missing or unexpectedly small.'
    }

    $extractDirectory = Join-Path $tempDirectory 'extracted'
    Expand-Archive -LiteralPath $archivePath -DestinationPath $extractDirectory -Force
    $ffmpegExecutable = Get-ChildItem -Path $extractDirectory -Filter 'ffmpeg.exe' -File -Recurse | Select-Object -First 1
    if (-not $ffmpegExecutable) {
        throw 'The downloaded FFmpeg archive did not contain ffmpeg.exe.'
    }

    $ffmpegVersion = (& $ffmpegExecutable.FullName -version 2>&1 | Select-Object -First 1 | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($ffmpegVersion)) {
        throw 'The downloaded FFmpeg executable failed its version check.'
    }

    Copy-Item -LiteralPath $ffmpegExecutable.FullName -Destination $ffmpegPath -Force
    Write-Host "Verified $ffmpegVersion" -ForegroundColor Green

    Write-Host 'Including third-party licence texts...' -ForegroundColor Cyan
    Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/yt-dlp/yt-dlp/master/LICENSE' -OutFile (Join-Path $licenseDirectory 'yt-dlp-LICENSE.txt')
    Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/FFmpeg/FFmpeg/master/COPYING.GPLv3' -OutFile (Join-Path $licenseDirectory 'FFmpeg-GPLv3.txt')

    $notice = @"
Third-party components bundled with Media Downloader

yt-dlp
Version: $ytDlpVersion
Project: https://github.com/yt-dlp/yt-dlp
Licence text: tools/licenses/yt-dlp-LICENSE.txt

FFmpeg
Release: $($release.tag_name)
Build asset: $($asset.name)
Project: https://github.com/FFmpeg/FFmpeg
Windows build provider: https://github.com/BtbN/FFmpeg-Builds
Licence text: tools/licenses/FFmpeg-GPLv3.txt

These components are separate third-party projects. Their respective licence terms apply.
"@
    Set-Content -LiteralPath (Join-Path $toolsDirectory 'THIRD-PARTY-NOTICES.txt') -Value $notice -Encoding UTF8

    Write-Host 'Both tools were downloaded, verified and prepared for publishing.' -ForegroundColor Green
}
finally {
    if (Test-Path $tempDirectory) {
        Remove-Item -LiteralPath $tempDirectory -Recurse -Force -ErrorAction SilentlyContinue
    }
}