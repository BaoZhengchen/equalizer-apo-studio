; Equalizer APO Studio — single-file all-in-one installer
; Build with Inno Setup 7 (ISCC.exe) via build-installer.ps1.
; Payload layout expected in ./payload (created by build-installer.ps1):
;   payload/apo-studio/         self-contained WinUI 3 frontend
;   payload/ash_toolset_zh/     modified ASH Toolset 4.2.3 engine
; Vendor files:
;   vendor/equalizer-apo/EqualizerAPO-x64-1.4.2.exe  (official NSIS installer, GPL-2.0)
;   vendor/equalizer-apo/EqualizerAPO-src-1.4.2.zip  (official source, GPL-2.0)

#define MyAppName "Equalizer APO Studio"
#define MyAppVersion "0.2.0"
#define MyAppPublisher "Bao Zhengchen"
#define MyAppURL "https://github.com/BaoZhengchen/equalizer-apo-studio"
#define MyAppExeName "ApoStudio.exe"

[Setup]
AppId={{B1C671AD-EF32-4C44-A3E9-10E12A86D78F}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
AppCopyright=Copyright (c) 2026 Bao Zhengchen; third-party components retain their licenses.
DefaultDirName={autopf}\APO Studio
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
AllowNoIcons=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=output
OutputBaseFilename=EqualizerAPOStudio-Setup-0.2.0
SetupIconFile=..\apo-studio\Assets\AppIcon.ico
LicenseFile=installer-license.txt
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
SetupLogging=yes
CloseApplications=yes
RestartApplications=no
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}
MinVersion=10.0.17763
VersionInfoVersion=0.2.0.0
VersionInfoTextVersion=0.2.0
VersionInfoProductTextVersion=0.2.0
VersionInfoProductName={#MyAppName}
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppName} Setup
VersionInfoCopyright=Copyright (c) 2026 Bao Zhengchen
VersionInfoOriginalFileName=EqualizerAPOStudio-Setup-0.2.0.exe

[Languages]
Name: "chinesesimplified"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: checkedonce

[Files]
; WinUI frontend (self-contained .NET 10 / Windows App SDK 1.8 runtime)
Source: "payload\apo-studio\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
; Modified ASH Toolset 简体中文 engine
Source: "payload\ash_toolset_zh\*"; DestDir: "{app}\engine\ash_toolset_zh"; Flags: ignoreversion recursesubdirs createallsubdirs
; Project documents / licenses in the installation folder
Source: "..\README.md"; DestDir: "{app}\licenses"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}\licenses"; Flags: ignoreversion
Source: "..\LICENSING.md"; DestDir: "{app}\licenses"; Flags: ignoreversion
Source: "..\NOTICE.md"; DestDir: "{app}\licenses"; Flags: ignoreversion
Source: "..\THIRD_PARTY_NOTICES.md"; DestDir: "{app}\licenses"; Flags: ignoreversion
Source: "installer-license.txt"; DestDir: "{app}\licenses"; Flags: ignoreversion
Source: "..\ash-toolset-zh\src\data\external\font\OFL-NotoSansSC.txt"; DestDir: "{app}\licenses"; Flags: ignoreversion
Source: "licenses-extra\*"; DestDir: "{app}\licenses\third-party"; Flags: ignoreversion recursesubdirs createallsubdirs
; Official Equalizer APO 1.4.2 (GPL-2.0): installer in {tmp}, docs/source in licenses\equalizer-apo
Source: "vendor\equalizer-apo\EqualizerAPO-x64-1.4.2.exe"; DestDir: "{tmp}"; DestName: "EqualizerAPO-x64-1.4.2.exe"; Flags: deleteafterinstall ignoreversion
Source: "vendor\equalizer-apo\*"; DestDir: "{app}\licenses\equalizer-apo"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autodesktop}\Equalizer APO Studio"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon; Comment: "Equalizer APO Studio"
Name: "{group}\Equalizer APO Studio"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"

[Run]
; Only run Equalizer APO's official installer if EAPO is not already installed.
; /S suppresses the NSIS wizard pages; EAPO still launches DeviceSelector.exe so
; the user can choose the playback devices on which APO should be enabled.
Filename: "{tmp}\EqualizerAPO-x64-1.4.2.exe"; Parameters: "/S"; StatusMsg: "正在安装 Equalizer APO 1.4.2… 如出现 Device Selector，请选择要启用音效的播放设备。"; Flags: waituntilterminated; Check: NeedEapo
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent

[Code]
function EapoInstalled: Boolean;
begin
  Result := FileExists(ExpandConstant('{autopf}\EqualizerAPO\EqualizerAPO.dll'));
end;

function NeedEapo: Boolean;
begin
  Result := not EapoInstalled;
end;
