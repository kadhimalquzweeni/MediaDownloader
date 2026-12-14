# Windows installer

The release workflow downloads and verifies the current Windows builds of yt-dlp and static FFmpeg, places them in \`MediaDownloader/tools\`, publishes the self-contained application, and compiles this Inno Setup definition.

To compile locally:

1. Install the .NET 10 SDK.
2. Install Inno Setup 6.
3. Run \`.github/scripts/Prepare-PackagedTools.ps1\` from PowerShell.
4. Publish the app to \`artifacts/MediaDownloader\` using the same command as \`.github/workflows/build.yml\`.
5. Run Inno Setup Compiler against \`installer/MediaDownloader.iss\`, defining \`MyAppVersion\` if desired.

The installer copies the complete publish directory, including the \`tools\` folder and third-party licence notices. Engine updates made from the application are stored in the current user's LocalAppData folder so they work when the application is installed under Program Files.