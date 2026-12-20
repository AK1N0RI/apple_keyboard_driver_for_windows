#define AppName "Apple Keyboard Remapper"
#define AppVersion "1.0.0"
#define AppPublisher "Apple Keyboard Remapper"
#define AppExeName "AppleKeyboardRemapper.App.exe"

[Setup]
AppId={{E4271AB6-31AD-4A60-B3BC-EC72026CA0FC}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={localappdata}\Programs\Apple Keyboard Remapper
DefaultGroupName={#AppName}
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
OutputDir=..\release
OutputBaseFilename=AppleKeyboardRemapper-Setup
Compression=lzma
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest

[Tasks]
Name: "startup"; Description: "Windowsへのサインイン時に自動起動する"; GroupDescription: "追加設定:"

[Files]
Source: "..\release\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{autostartup}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: startup

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{#AppName}を起動する"; Flags: postinstall nowait skipifsilent
