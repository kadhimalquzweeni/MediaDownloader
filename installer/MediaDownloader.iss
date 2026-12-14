#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif

#define MyAppName "Media Downloader"
#define MyAppExeName "Media Downloader.exe"

[Setup]
AppId={{A6C8F4D2-9B31-4E75-AC12-8D3F6E7B9021}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher=Media Downloader
DefaultDirName={autopf}\Media Downloader
DefaultGroupName=Media Downloader
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=admin
OutputDir=..\artifacts
OutputBaseFilename=Media Downloader Setup
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\MediaDownloader\Assets\Icons\MediaDownloader.ico
ChangesAssociations=no

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"

[Files]
Source: "..\artifacts\MediaDownloader\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Media Downloader"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\Media Downloader"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch Media Downloader"; Flags: postinstall nowait skipifsilent