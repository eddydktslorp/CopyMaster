Unicode true
!include "MUI2.nsh"

!ifndef APP_VERSION
  !define APP_VERSION "1.1.0"
!endif
!ifndef APP_VERSION_QUAD
  !define APP_VERSION_QUAD "1.1.0.0"
!endif
!ifndef SOURCE_EXE
  !define SOURCE_EXE "..\build\CopyMaster.exe"
!endif
!ifndef OUTPUT_SETUP
  !define OUTPUT_SETUP "..\release\CopyMaster-Setup-1.1.0-x64.exe"
!endif
!ifndef ICON_PATH
  !define ICON_PATH "..\resources\icon.ico"
!endif

!define APP_NAME "CopyMaster"
!define APP_PUBLISHER "eddydktslorp"
!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\CopyMaster"
!define SETTINGS_KEY "Software\CopyMaster"

Name "Instalación de ${APP_NAME}"
Caption "Instalación de ${APP_NAME}"
OutFile "${OUTPUT_SETUP}"
InstallDir "$LOCALAPPDATA\Programs\${APP_NAME}"
InstallDirRegKey HKCU "${SETTINGS_KEY}" "InstallDir"
RequestExecutionLevel user
SetCompressor /SOLID lzma
BrandingText "${APP_NAME} ${APP_VERSION}"

!define MUI_ICON "${ICON_PATH}"
!define MUI_UNICON "${ICON_PATH}"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP_NAME}.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Iniciar CopyMaster"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Spanish"
!insertmacro MUI_LANGUAGE "English"

VIProductVersion "${APP_VERSION_QUAD}"
VIAddVersionKey "ProductName" "${APP_NAME}"
VIAddVersionKey "CompanyName" "${APP_PUBLISHER}"
VIAddVersionKey "FileDescription" "Instalador de ${APP_NAME}"
VIAddVersionKey "FileVersion" "${APP_VERSION}"
VIAddVersionKey "ProductVersion" "${APP_VERSION}"
VIAddVersionKey "LegalCopyright" "Copyright (c) 2027 ${APP_PUBLISHER}"

Section "CopyMaster" SecMain
  SectionIn RO
  DetailPrint "Cerrando instancias anteriores de CopyMaster..."
  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /IM CopyMaster.exe /F'
  Pop $0
  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /IM CopyMaster-Portable-${APP_VERSION}-x64.exe /F'
  Pop $0
  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /IM CopyMaster-Portable-2.0.0-x64.exe /F'
  Pop $0
  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /IM CopyMaster-Portable-2.1.0-x64.exe /F'
  Pop $0
  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /IM CopyMaster-Portable-2.2.0-x64.exe /F'
  Pop $0
  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /IM CopyMaster-Portable-2.3.0-x64.exe /F'
  Pop $0
  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /IM CopyMaster-Portable-1.0.0-x64.exe /F'
  Pop $0
  Sleep 650

  SetOutPath "$INSTDIR"
  File "/oname=${APP_NAME}.exe" "${SOURCE_EXE}"
  WriteUninstaller "$INSTDIR\Uninstall.exe"

  WriteRegStr HKCU "${SETTINGS_KEY}" "InstallDir" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayName" "${APP_NAME}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "Publisher" "${APP_PUBLISHER}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayIcon" "$INSTDIR\${APP_NAME}.exe"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${UNINSTALL_KEY}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoRepair" 1
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "EstimatedSize" 1024

  CreateDirectory "$SMPROGRAMS\${APP_NAME}"
  CreateShortcut "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk" "$INSTDIR\${APP_NAME}.exe"
  CreateShortcut "$SMPROGRAMS\${APP_NAME}\Desinstalar ${APP_NAME}.lnk" "$INSTDIR\Uninstall.exe"
  CreateShortcut "$DESKTOP\${APP_NAME}.lnk" "$INSTDIR\${APP_NAME}.exe"
SectionEnd

Section "Uninstall"
  DetailPrint "Cerrando CopyMaster..."
  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /IM CopyMaster.exe /F'
  Pop $0
  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /IM CopyMaster-Portable-${APP_VERSION}-x64.exe /F'
  Pop $0
  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /IM CopyMaster-Portable-2.0.0-x64.exe /F'
  Pop $0
  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /IM CopyMaster-Portable-2.1.0-x64.exe /F'
  Pop $0
  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /IM CopyMaster-Portable-2.2.0-x64.exe /F'
  Pop $0
  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /IM CopyMaster-Portable-2.3.0-x64.exe /F'
  Pop $0
  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /IM CopyMaster-Portable-1.0.0-x64.exe /F'
  Pop $0
  Sleep 500

  Delete "$INSTDIR\Uninstall.exe"
  Delete "$INSTDIR\${APP_NAME}.exe"
  ; No se borra CopyMasterData: el historial del usuario debe conservarse.
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_NAME}\Desinstalar ${APP_NAME}.lnk"
  RMDir "$SMPROGRAMS\${APP_NAME}"
  Delete "$DESKTOP\${APP_NAME}.lnk"
  DeleteRegKey HKCU "${UNINSTALL_KEY}"
  DeleteRegKey HKCU "${SETTINGS_KEY}"
SectionEnd
