; The NSIS edition of the test app. Built by tools\TestUninstall.ps1 (makensis /DProduct /DProductId /DSourceDir /DOutput).

Unicode true

!define UninstallKey "Software\Microsoft\Windows\CurrentVersion\Uninstall\MppTest-${ProductId}"

Name "${Product}"
OutFile "${Output}"
InstallDir "$PROGRAMFILES64\MPP Test Publisher\${Product}"
RequestExecutionLevel admin
AutoCloseWindow true

Page instfiles
UninstPage instfiles

Section
    SetShellVarContext all
    SetRegView 64
    SetOutPath "$INSTDIR"
    File "${SourceDir}\MppTestApp.*"
    CreateShortcut "$SMPROGRAMS\${Product}.lnk" "$INSTDIR\MppTestApp.exe"
    WriteUninstaller "$INSTDIR\uninst.exe"
    WriteRegStr HKLM "${UninstallKey}" "DisplayName" "${Product}"
    WriteRegStr HKLM "${UninstallKey}" "DisplayVersion" "1.2.3"
    WriteRegStr HKLM "${UninstallKey}" "Publisher" "MPP Test Publisher"
    WriteRegStr HKLM "${UninstallKey}" "InstallLocation" "$INSTDIR"
    WriteRegStr HKLM "${UninstallKey}" "UninstallString" '"$INSTDIR\uninst.exe"'
SectionEnd

Function un.onInit
    MessageBox MB_YESNO "Remove ${Product}?" /SD IDYES IDYES remove
    Abort
    remove:
FunctionEnd

Section Uninstall
    ; AutoCloseWindow is for the installer only
    SetAutoClose true
    SetShellVarContext all
    SetRegView 64
    Delete "$SMPROGRAMS\${Product}.lnk"
    Delete "$INSTDIR\MppTestApp.*"
    Delete "$INSTDIR\uninst.exe"
    RMDir "$INSTDIR"
    DeleteRegKey HKLM "${UninstallKey}"
SectionEnd
