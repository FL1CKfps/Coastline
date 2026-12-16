; Coastline Windows installer, GPL-3.0-or-later
Unicode true
RequestExecutionLevel user
SetCompressor /SOLID lzma
!include "MUI2.nsh"
!include "x64.nsh"
!include "LogicLib.nsh"
!include "FileFunc.nsh"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\Coastline"
!define MUI_ICON "out\Coastline.ico"
!define MUI_UNICON "out\Coastline.ico"
Name "Coastline"
OutFile "dist\Coastline-Setup-1.2.0.exe"
InstallDir "$LOCALAPPDATA\Programs\Coastline"
VIProductVersion "1.2.0.1"
VIAddVersionKey "ProductName" "Coastline"
VIAddVersionKey "FileDescription" "Coastline setup for Windows x64"
VIAddVersionKey "LegalCopyright" "Coastline contributors · GPL-3.0-or-later"
VIAddVersionKey "FileVersion" "1.2.0.1"
VIAddVersionKey "ProductVersion" "1.2.0 Preview 1"
!define MUI_WELCOMEPAGE_TITLE "Install Coastline"
!define MUI_WELCOMEPAGE_TEXT "Install the Windows launcher and native runtime for your account.$\r$\n$\r$\nCoastline will ask before downloading support files the first time you open it. A compatible local game installation is required."
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "LICENSE"
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\Coastline.exe"
!define MUI_FINISHPAGE_RUN_NOTCHECKED
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "Coastline requires 64-bit Windows."
    Abort
  ${EndIf}
FunctionEnd

Section "Coastline"
  SetShellVarContext current
  SetRegView 64
  SetOutPath "$INSTDIR"
  File "out\Coastline.exe"
  File "LICENSE"
  File "CREDITS.md"
  File "THIRD-PARTY.txt"
  File "START-HERE.txt"
  SetOutPath "$INSTDIR\Engine"
  File "out\Engine\CoastlineCore.exe"
  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\Coastline.lnk" "$INSTDIR\Coastline.exe"
  WriteRegStr HKCU "${KEY}" "DisplayName" "Coastline"
  WriteRegStr HKCU "${KEY}" "DisplayVersion" "1.2.0 Preview 1"
  WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\Coastline.exe"
  WriteRegStr HKCU "${KEY}" "Publisher" "Coastline contributors"
  WriteRegStr HKCU "${KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${KEY}" "URLInfoAbout" "https://github.com/FL1CKfps/Coastline"
  WriteRegDWORD HKCU "${KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${KEY}" "NoRepair" 1
SectionEnd

Section "Uninstall"
  SetShellVarContext current
  SetRegView 64
  StrCmp "$INSTDIR" "$LOCALAPPDATA\Programs\Coastline" +2
  Abort
  Delete "$SMPROGRAMS\Coastline.lnk"
  Delete "$INSTDIR\Coastline.exe"
  Delete "$INSTDIR\Engine\CoastlineCore.exe"
  Delete "$INSTDIR\LICENSE"
  Delete "$INSTDIR\CREDITS.md"
  Delete "$INSTDIR\THIRD-PARTY.txt"
  Delete "$INSTDIR\START-HERE.txt"
  !include "dist\components-uninstall.nsh"
  RMDir "$INSTDIR\Engine"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKCU "${KEY}"
SectionEnd
