Unicode True
ManifestDPIAware True
RequestExecutionLevel user
SetCompressor /SOLID lzma
SetCompressorDictSize 32
SetDatablockOptimize on
CRCCheck force
!include MUI2.nsh
!include x64.nsh
!include LogicLib.nsh
!include FileFunc.nsh
!define PRODUCT "酒馆手记"
!define VERSION "0.5.0"
!define WEBSITE "https://tavern.fanapi.cc/"
!define APPKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\TavernCompanion"
Name "${PRODUCT}"
OutFile "..\dist\Tavern-${VERSION}-Setup-x64.exe"
InstallDir "$LOCALAPPDATA\Programs\Tavern"
BrandingText "酒馆手记   v${VERSION}"
VIProductVersion "${VERSION}.0"
VIAddVersionKey "ProductName" "${PRODUCT}"
VIAddVersionKey "FileDescription" "酒馆手记 Windows x64 安装程序"
VIAddVersionKey "LegalCopyright" "Copyright (c) 2026 Tavern contributors"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "ProductVersion" "${VERSION}"
!define MUI_ICON "..\desktop\Style\mug.ico"
!define MUI_UNICON "..\desktop\Style\mug.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "welcome.bmp"
!define MUI_WELCOMEFINISHPAGE_BITMAP_STRETCH FitControl
!define MUI_WELCOMEPAGE_TITLE "欢迎安装酒馆手记"
!define MUI_WELCOMEPAGE_TEXT "国服酒馆战棋的 Windows 桌面助手。$\r$\n$\r$\n安装程序会为当前用户安装酒馆手记和离线教练，无需另装运行时。$\r$\n$\r$\n更新前请先退出酒馆手记。如已收进系统托盘，请右键图标并选择「退出酒馆手记」。"
!define MUI_ABORTWARNING
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\Tavern.exe"
!define MUI_FINISHPAGE_RUN_TEXT "打开酒馆手记"
!define MUI_FINISHPAGE_SHOWREADME
!define MUI_FINISHPAGE_SHOWREADME_FUNCTION addDesktop
!define MUI_FINISHPAGE_SHOWREADME_TEXT "创建桌面快捷方式"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "SimpChinese"

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_OK|MB_ICONSTOP "请在 64 位 Windows 上安装酒馆手记。" /SD IDOK
    Abort
  ${EndIf}
  SetShellVarContext current
  SetRegView 64
  ReadRegStr $0 HKCU "${APPKEY}" "InstallLocation"
  ${If} $0 != ""
    StrCpy $INSTDIR "$0"
  ${EndIf}
FunctionEnd

Function addDesktop
  CreateShortcut "$DESKTOP\酒馆手记.lnk" "$INSTDIR\Tavern.exe" "" "$INSTDIR\Tavern.exe"
  WriteRegDWORD HKCU "${APPKEY}" "DesktopShortcut" 1
FunctionEnd

Section "酒馆手记"
  SetShellVarContext current
  SetRegView 64
  ; Never unpack over files that belong to a different application.
  IfFileExists "$INSTDIR\*.*" 0 fresh
  ReadRegStr $0 HKCU "${APPKEY}" "InstallLocation"
  StrCmp $0 "$INSTDIR" 0 occupied
  IfFileExists "$INSTDIR\Uninstall.exe" fresh occupied
  occupied:
    MessageBox MB_OK|MB_ICONSTOP "安装目录已被占用。请选择一个空文件夹。" /SD IDOK
    Abort
  fresh:
  SetOutPath "$INSTDIR"
  File "..\dist\Tavern.exe"
  File "..\dist\coach.exe"
  File "..\dist\LICENSE"
  File "..\dist\NOTICE.md"
  File "..\dist\README.md"
  File "..\dist\ThirdPartyNotices.txt"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\酒馆手记.lnk" "$INSTDIR\Tavern.exe" "" "$INSTDIR\Tavern.exe"
  WriteRegStr HKCU "${APPKEY}" "DisplayName" "${PRODUCT}"
  WriteRegStr HKCU "${APPKEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${APPKEY}" "DisplayIcon" "$INSTDIR\Tavern.exe"
  WriteRegStr HKCU "${APPKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${APPKEY}" "Publisher" "Tavern contributors"
  WriteRegStr HKCU "${APPKEY}" "URLInfoAbout" "${WEBSITE}"
  WriteRegStr HKCU "${APPKEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${APPKEY}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKCU "${APPKEY}" "NoModify" 1
  WriteRegDWORD HKCU "${APPKEY}" "NoRepair" 1
  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  WriteRegDWORD HKCU "${APPKEY}" "EstimatedSize" $0
SectionEnd

Section "Uninstall"
  SetShellVarContext current
  SetRegView 64
  ReadRegStr $0 HKCU "${APPKEY}" "InstallLocation"
  StrCmp $0 "$INSTDIR" +2
    Abort
  ClearErrors
  Delete "$INSTDIR\Tavern.exe"
  IfErrors busy 0
  Delete "$INSTDIR\coach.exe"
  IfErrors busy 0
  Delete "$INSTDIR\LICENSE"
  Delete "$INSTDIR\NOTICE.md"
  Delete "$INSTDIR\README.md"
  Delete "$INSTDIR\ThirdPartyNotices.txt"
  Delete "$SMPROGRAMS\酒馆手记.lnk"
  ReadRegDWORD $0 HKCU "${APPKEY}" "DesktopShortcut"
  ${If} $0 == 1
    Delete "$DESKTOP\酒馆手记.lnk"
  ${EndIf}
  DeleteRegKey HKCU "${APPKEY}"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  Goto done
  busy:
    MessageBox MB_OK|MB_ICONSTOP "请关闭酒馆手记后再卸载。" /SD IDOK
    Abort
  done:
SectionEnd
