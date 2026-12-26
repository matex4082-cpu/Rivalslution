Unicode true
!include "MUI2.nsh"
Name "Rivalslution"
OutFile "Instalar_Rivalslution.exe"
InstallDir "$LOCALAPPDATA\Rivalslution"
RequestExecutionLevel user
!define MUI_ICON "icono.ico"
!define MUI_UNICON "icono.ico"
!define MUI_FINISHPAGE_RUN "$INSTDIR\Rivalslution.exe"
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Spanish"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\Rivalslution"
Section
  SetOutPath "$INSTDIR"
  File "Rivalslution.exe"
  WriteUninstaller "$INSTDIR\Desinstalar.exe"
  CreateShortcut "$DESKTOP\Rivalslution.lnk" "$INSTDIR\Rivalslution.exe"
  CreateShortcut "$SMPROGRAMS\Rivalslution.lnk" "$INSTDIR\Rivalslution.exe"
  WriteRegStr HKCU "${KEY}" "DisplayName" "Rivalslution"
  WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\Rivalslution.exe"
  WriteRegStr HKCU "${KEY}" "UninstallString" '"$INSTDIR\Desinstalar.exe"'
SectionEnd
Section "Uninstall"
  Delete "$DESKTOP\Rivalslution.lnk"
  Delete "$SMPROGRAMS\Rivalslution.lnk"
  Delete "$INSTDIR\Rivalslution.exe"
  Delete "$INSTDIR\Desinstalar.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKCU "${KEY}"
SectionEnd
