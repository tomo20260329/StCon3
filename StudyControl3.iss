#define MyAppName "StudyControl3"
#define MyAppVersion "1.5.3"
#define MyAppPublisher "StudyControl3"
#define MyAppExeName "StudyControl3.exe"
#ifndef PublishDir
  #define PublishDir "..\publish"
#endif
#ifndef SetupIconPath
  #define SetupIconPath "..\StudyControl3\Assets\my-icon.ico"
#endif

[Setup]
AppId={{1CC3EC18-58D7-46B5-90DE-A9C39D9F0C75}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}
SetupIconFile={#SetupIconPath}
OutputDir=..\dist
OutputBaseFilename=StudyControl3-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=admin

[Languages]
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[Tasks]
Name: "desktopicon"; Description: "デスクトップにショートカットを作成"; GroupDescription: "追加のショートカット:"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\StudyControl3"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\StudyControl3"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "StudyControl3を起動"; Flags: nowait postinstall skipifsilent
