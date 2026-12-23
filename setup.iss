[Setup]
AppName=Ente Auth Community
AppVersion=1.0.16
DefaultDirName={autopf}\EnteAuthCommunity
DefaultGroupName=Ente Auth Community
OutputDir=Output
OutputBaseFilename=EnteAuth-Setup
SetupIconFile=src\Ente.Auth.App\Assets\EnteAuth.ico
UninstallDisplayIcon={app}\EnteAuthCommunity-v1.0.16.ico
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
CloseApplications=force
RestartApplications=no

[Files]
Source: "publish_output\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "src\Ente.Auth.App\Assets\EnteAuth.ico"; DestDir: "{app}"; DestName: "EnteAuthCommunity-v1.0.16.ico"; Flags: ignoreversion

[Icons]
Name: "{group}\Ente Auth Community"; Filename: "{app}\Ente.Auth.App.exe"; IconFilename: "{app}\EnteAuthCommunity-v1.0.16.ico"
Name: "{autodesktop}\Ente Auth Community"; Filename: "{app}\Ente.Auth.App.exe"; IconFilename: "{app}\EnteAuthCommunity-v1.0.16.ico"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Run]
Filename: "{app}\Ente.Auth.App.exe"; WorkingDir: "{app}"; Description: "{cm:LaunchProgram,Ente Auth Community}"; Flags: nowait postinstall runasoriginaluser; Check: ShouldLaunchApplication

[Code]
function ShouldLaunchApplication: Boolean;
begin
  Result := (not WizardSilent) or (ExpandConstant('{param:AUTOLAUNCH|0}') = '1');
end;
