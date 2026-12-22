; Mass Package Purger - Inno Setup script.
; Built by installer\Build-Installer.ps1:  ISCC /DAppVersion=X.Y.Z /DSourceDir=<publish folder> /DOutputDir=<folder> MassPackagePurger.iss
;
; .NET is inside the program folder, nothing else has to be installed. The app keeps Settings.json, History.json, Backups\ and Logs\ next to
; its exe: updates replace only the program files, and uninstalling leaves those four where they are. The app always runs as
; administrator, so setup asks for it too.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\dist\publish"
#endif
#ifndef OutputDir
  #define OutputDir "..\dist"
#endif
#define AppName "Mass Package Purger"
#define ShortName "MassPackagePurger"
#define AppExe "MassPackagePurger.exe"

[Setup]
AppId={{17C96FD4-DE82-43E1-B8F8-5CDE65F58430}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Dorennor
AppPublisherURL=https://github.com/Dorennor/VR.MassPackagePurger
VersionInfoVersion={#AppVersion}.0
DefaultDirName={code:GetDefaultDir}
DisableDirPage=no
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.18362
OutputDir={#OutputDir}
OutputBaseFilename=MassPackagePurgerSetup-{#AppVersion}
SetupIconFile=..\App\VR.MassPackagePurger.UI.Shared\Assets\AppIcon.Dark.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
LicenseFile=..\LICENSE
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ShowLanguageDialog=auto
SetupLogging=no
CloseApplications=yes

; The languages of the app that Inno Setup has too; Greek, Vietnamese and Chinese get English.
[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "uk"; MessagesFile: "compiler:Languages\Ukrainian.isl"
Name: "ar"; MessagesFile: "compiler:Languages\Arabic.isl"
Name: "cs"; MessagesFile: "compiler:Languages\Czech.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "hu"; MessagesFile: "compiler:Languages\Hungarian.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "ja"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "ko"; MessagesFile: "compiler:Languages\Korean.isl"
Name: "nl"; MessagesFile: "compiler:Languages\Dutch.isl"
Name: "pl"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "pt"; MessagesFile: "compiler:Languages\Portuguese.isl"
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "sl"; MessagesFile: "compiler:Languages\Slovenian.isl"
Name: "sv"; MessagesFile: "compiler:Languages\Swedish.isl"
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "Settings.json,History.json,\Logs\*,\Backups\*,\Cache\*"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#ShortName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; AppUserModelID: "Dorennor.MassPackagePurger"
Name: "{autodesktop}\{#ShortName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; AppUserModelID: "Dorennor.MassPackagePurger"; Tasks: desktopicon

; shellexec: the app asks for administrator rights itself.
[Run]
Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: postinstall shellexec nowait skipifsilent

; The app updates itself with /SILENT /UPDATE=1 and comes back afterwards.
Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Flags: nowait; Check: IsUpdate

[Code]
function IsUpdate: Boolean;
begin
  Result := ExpandConstant('{param:UPDATE|0}') = '1';
end;

function GetDefaultDir(Param: String): String;
begin
  if DirExists('D:\Programs') then
    Result := 'D:\Programs\{#AppName}'
  else
    Result := ExpandConstant('{autopf}\{#AppName}');
end;
