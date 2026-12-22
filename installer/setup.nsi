Unicode true
; KOCH Tools - installer (KOCH Engineering)
; Build: build both projects (Release), then  makensis installer\setup.nsi
!ifndef LOADER
  !define LOADER "..\Source\Loader\bin\Release\net48"
!endif
!ifndef CORE
  !define CORE "..\Source\Core\bin\Release\net48"
!endif
!include "MUI2.nsh"
!include "x64.nsh"
!include "LogicLib.nsh"
!include "FileFunc.nsh"

Var Hot   ; 1 = /HOT: update while Alibre Design runs (only the core; the loader must be unchanged)

!define APPNAME   "KOCH Tools (Alibre add-on)"
; copyright years: first published 2026, up to the year this installer is built
!define /date BUILDYEAR "%Y"
!if ${BUILDYEAR} == 2026
  !define CYEARS "2026"
!else
  !define CYEARS "2026-${BUILDYEAR}"
!endif
!define VERSION   "0.1.0"
!define PUBLISHER "KOCH Engineering"
!define ADDONID   "{41DD7C73-08B8-4954-B652-71D0143C6AEF}"
!define NAME      "KochTools"
!define UNINSTKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\${NAME}"
; the loader in this installer - an update while Alibre runs (/HOT) is only possible if the installed one is the same
!getdllversion "${LOADER}\${NAME}.dll" LOADERV_
!define /math LOADERV_HI ${LOADERV_1} << 16
!define /math LOADERV_HI2 ${LOADERV_HI} | ${LOADERV_2}
!define /math LOADERV_LO ${LOADERV_3} << 16
!define /math LOADERV_LO2 ${LOADERV_LO} | ${LOADERV_4}

Name "${APPNAME}"
OutFile "KOCH-Tools-Setup-${VERSION}.exe"
RequestExecutionLevel admin
SetCompressor /SOLID lzma
BrandingText "${PUBLISHER} - Henrik J. Koch, Denmark"

VIProductVersion "${VERSION}.0"
VIAddVersionKey "ProductName" "${APPNAME}"
VIAddVersionKey "CompanyName" "${PUBLISHER}"
VIAddVersionKey "FileDescription" "Installer for ${APPNAME}"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "LegalCopyright" "(c) ${CYEARS} ${PUBLISHER}"
VIAddVersionKey "Comments" "Developed by ${PUBLISHER} (Henrik J. Koch, Denmark)"

!define MUI_ICON   "${LOADER}\${NAME}.ico"
!define MUI_UNICON "${LOADER}\${NAME}.ico"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "KOCH Tools for Alibre Design"
!define MUI_WELCOMEPAGE_TEXT "KOCH Engineering - Henrik J. Koch - Denmark - © ${CYEARS}$\r$\nBuilt with Claude (Anthropic).$\r$\n$\r$\nSmall tools for Alibre Design: a screw generator with modelled ISO thread and a colour palette helper - and more to come.$\r$\n$\r$\nRequires Alibre Design (64-bit).$\r$\n$\r$\nPlease close Alibre Design before you continue."
!define MUI_FINISHPAGE_TEXT "KOCH Tools is installed. Thank you for using a tool from KOCH Engineering.$\r$\n$\r$\nStart Alibre Design and click Add-on > KOCH Tools > Screws and nuts... or Colour palette..."
!define MUI_FINISHPAGE_SHOWREADME "$INSTDIR\README.txt"
!define MUI_FINISHPAGE_SHOWREADME_TEXT "Show README"
!define MUI_FINISHPAGE_SHOWREADME_NOTCHECKED
!define MUI_FINISHPAGE_LINK "KOCH Engineering on LinkedIn"
!define MUI_FINISHPAGE_LINK_LOCATION "https://www.linkedin.com/in/henrikjkoch/"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "..\LICENSE"
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

!macro CheckAlibre
  check_again:
  nsExec::ExecToStack 'cmd /c tasklist /FI "IMAGENAME eq Alibre Design.exe" /NH | find /I "Alibre Design.exe"'
  Pop $0
  Pop $1
  ${If} $0 == 0
    ${If} ${Silent}
      ; silent update right after Alibre was closed: give it up to 10 s to finish closing
      IntOp $R9 $R9 + 1
      ${If} $R9 < 5
        Sleep 2000
        Goto check_again
      ${EndIf}
    ${EndIf}
    ; never wait unseen: also a silent install says that Alibre must be closed (no /SD, so the box is always shown)
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION|MB_TOPMOST "${APPNAME}:$\r$\nAlibre Design is running. Close Alibre Design and click Retry." IDRETRY check_again
    Abort
  ${EndIf}
!macroend

Function .onInit
  SetShellVarContext all
  StrCpy $INSTDIR "$APPDATA\Alibre AddOns\${NAME}"
  ; /HOT (from the add-on's own update, Alibre running): only if the installed loader is this one,
  ; otherwise exit with code 3 and change nothing - the update then runs when Alibre closes
  StrCpy $Hot 0
  ${GetParameters} $R0
  ClearErrors
  ${GetOptions} $R0 "/HOT" $R1
  ${IfNot} ${Errors}
    StrCpy $Hot 1
    ClearErrors
    GetDLLVersion "$INSTDIR\${NAME}.dll" $R2 $R3
    ${If} ${Errors}
    ${OrIf} $R2 != ${LOADERV_HI2}
    ${OrIf} $R3 != ${LOADERV_LO2}
      SetErrorLevel 3
      Quit
    ${EndIf}
  ${EndIf}
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "Alibre Design requires 64-bit Windows." /SD IDOK
    Abort
  ${EndIf}
  SetRegView 64
  ; Alibre Design installed?
  StrCpy $R0 0
  FindFirst $R1 $R2 "$PROGRAMFILES64\Alibre Design*"
  loop:
    StrCmp $R2 "" done
    IfFileExists "$PROGRAMFILES64\$R2\Program\AlibreAddOn.dll" 0 +2
      StrCpy $R0 1
    FindNext $R1 $R2
    Goto loop
  done:
  FindClose $R1
  ${If} $R0 == 0
    MessageBox MB_YESNO|MB_ICONQUESTION "No Alibre Design installation was found on this computer. Install anyway?" /SD IDYES IDYES +2
    Abort
  ${EndIf}
FunctionEnd

Section "Install"
  SetRegView 64
  SetOutPath "$INSTDIR"
  ${IfNot} $Hot == 1
    ; (with /HOT Alibre runs and has the unchanged loader open - it is left as it is;
    ;  the add-on then reloads its core itself)
    !insertmacro CheckAlibre
    SetOverwrite on
    File "${LOADER}\${NAME}.dll"
    File "${LOADER}\${NAME}.adc"
    File "${LOADER}\${NAME}.ico"
  ${EndIf}
  SetOverwrite on
  File "${CORE}\${NAME}.Core.dll"
  File "${CORE}\linkedin.png"
  File "README.txt"
  File "/oname=LICENSE.txt" "..\LICENSE"


  ; Register the add-on with Alibre
  WriteRegStr HKLM "SOFTWARE\Alibre Design Add-Ons" "${ADDONID}" "$INSTDIR"

  ; Uninstall entry in Windows Settings
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  WriteRegStr HKLM "${UNINSTKEY}" "DisplayName" "${APPNAME}"
  WriteRegStr HKLM "${UNINSTKEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKLM "${UNINSTKEY}" "Publisher" "${PUBLISHER}"
  WriteRegStr HKLM "${UNINSTKEY}" "URLInfoAbout" "https://github.com/KOCH-Engineering/alibre-koch-tools"
  WriteRegStr HKLM "${UNINSTKEY}" "DisplayIcon" "$INSTDIR\${NAME}.ico"
  WriteRegStr HKLM "${UNINSTKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKLM "${UNINSTKEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKLM "${UNINSTKEY}" "NoModify" 1
  WriteRegDWORD HKLM "${UNINSTKEY}" "NoRepair" 1
  WriteRegDWORD HKLM "${UNINSTKEY}" "EstimatedSize" 600
SectionEnd

Section "Uninstall"
  !insertmacro CheckAlibre
  SetRegView 64
  DeleteRegValue HKLM "SOFTWARE\Alibre Design Add-Ons" "${ADDONID}"
  DeleteRegKey HKLM "${UNINSTKEY}"
  Delete "$INSTDIR\${NAME}.dll"
  Delete "$INSTDIR\${NAME}.Core.dll"
  Delete "$INSTDIR\${NAME}.adc"
  Delete "$INSTDIR\${NAME}.ico"
  Delete "$INSTDIR\linkedin.png"
  Delete "$INSTDIR\README.txt"
  Delete "$INSTDIR\LICENSE.txt"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir  "$INSTDIR"
SectionEnd

Function un.onInit
  SetShellVarContext all
  SetRegView 64
FunctionEnd
