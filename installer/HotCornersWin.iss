; 触发角 HotCornersWin · Inno Setup 安装脚本
; 环境：Inno Setup 7.1+（7.0 起内置官方简体中文 ChineseSimplified.isl）
; 构建：运行 build-setup.bat（先构建主程序，再编译本脚本）
; 产物：..\dist\Setup_HotCornersWin_v3.1.exe

#define AppName "触发角 HotCornersWin"
#define AppVersion "3.1.0"
#define AppVersionShort "v3.1"
#define AppExeName "HotCornersWin.exe"
#define AppPublisher "Personal Tool"
#define SourceExe "..\dist\HotCornersWin.exe"

[Setup]
AppId={{3FCA44B5-ED81-49F7-B615-E56C5075880B}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName}
AppPublisher={#AppPublisher}
AppComments=把屏幕四角变成快捷开关：锁屏 / 显示桌面 / 任务视图等
; 非管理安装模式落到 %LOCALAPPDATA%\Programs\HotCornersWin，管理安装模式落到 Program Files
DefaultDirName={autopf}\HotCornersWin
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
; 默认按当前用户安装（不弹 UAC）；启动时可选择「为所有用户安装」（弹 UAC）
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\dist
OutputBaseFilename=Setup_HotCornersWin_{#AppVersionShort}
SetupIconFile=Assets\installer.ico
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#AppExeName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
VersionInfoVersion={#AppVersion}.0
VersionInfoCompany={#AppPublisher}
VersionInfoDescription={#AppName} 安装向导
VersionInfoProductName={#AppName}
VersionInfoProductVersion={#AppVersion}
ShowLanguageDialog=no

[Languages]
Name: "chinesesimplified"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "autostart"; Description: "开机自启动（写入 Run 项）"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#SourceExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"; Comment: "把屏幕四角变成快捷操作区"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"; Comment: "把屏幕四角变成快捷操作区"; Tasks: desktopicon

[Registry]
; HKA：仅当前用户安装时写 HKCU，所有用户安装时写 HKLM
Root: HKA; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "HotCornersWin"; ValueData: """{app}\{#AppExeName}"" --tray"; Tasks: autostart; Flags: uninsdeletevalue
; 迁移旧的自研安装器（只写过 HKCU）：删掉它的卸载登记，卸载入口由本安装器接管
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Uninstall\HotCornersWin"; Flags: deletekey

[Run]
Filename: "{app}\{#AppExeName}"; Parameters: "--settings"; Description: "立即打开设置"; Flags: nowait postinstall skipifsilent runasoriginaluser

[Code]
procedure CurStepChanged(CurStep: TSetupStep);
begin
  { 未勾选开机自启动时，清掉旧版本或旧设置留下的 Run 值（HKA 随安装模式取 HKCU / HKLM） }
  if CurStep = ssPostInstall then
  begin
    if not WizardIsTaskSelected('autostart') then
      RegDeleteValue(HKA, 'Software\Microsoft\Windows\CurrentVersion\Run', 'HotCornersWin');
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  { 即使用户在托盘里开过自启动，卸载也一并清掉 }
  if CurUninstallStep = usUninstall then
    RegDeleteValue(HKA, 'Software\Microsoft\Windows\CurrentVersion\Run', 'HotCornersWin');
end;
