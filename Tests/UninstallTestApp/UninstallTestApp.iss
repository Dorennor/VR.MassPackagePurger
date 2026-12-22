; The test app for real uninstalls. Built by tools\TestUninstall.ps1:
;   ISCC /DProduct="MPP Test App" /DProductId=<guid> /DSourceDir=<build folder> /DOutputDir=<folder> /DOutputName=<name> UninstallTestApp.iss
; Uninstall removes only the program folder; what the app wrote elsewhere stays on purpose.

[Setup]
AppId={{{#ProductId}}
AppName={#Product}
AppVersion=1.2.3
AppPublisher=MPP Test Publisher
DefaultDirName={autopf}\MPP Test Publisher\{#Product}
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutputDir}
OutputBaseFilename={#OutputName}
UninstallDisplayName={#Product}
UninstallDisplayIcon={app}\MppTestApp.exe
Compression=lzma2/fast

[Files]
Source: "{#SourceDir}\MppTestApp.*"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#Product}"; Filename: "{app}\MppTestApp.exe"

[Run]
Filename: "{app}\MppTestApp.exe"; Parameters: "--seed ""{#Product}"""; Flags: runhidden waituntilterminated
