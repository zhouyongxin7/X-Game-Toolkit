; X Game Toolkit 安装脚本（Inno Setup 6）
; 与日期版同步：发新版时把 MyAppVersion / VersionInfoVersion 一起改。
; 安装到 Program Files 下的 X Game Toolkit，创建桌面快捷方式 + 开始菜单快捷方式，
; 带卸载程序，装完可勾选立即运行。安装程序需要管理员权限（软件本身就是 requireAdministrator）。
; 未签名：安装包和 exe 一样会被 Smart App Control / SmartScreen 拦截，这是已知限制。
; 中文语言文件随仓库提供（installer/Languages/ChineseSimplified.isl，来自 Inno Setup
; 官方仓库 jrsoftware/issrc，Inno Setup 许可证），因 CI runner 上的 Inno Setup
; 缺少该语言文件（compiler:Languages\ChineseSimplified.isl 找不到）。

#define MyAppName "X Game Toolkit"
#define MyAppVersion "26.12.6.1"
#define MyAppPublisher "Zhou Yongxin"
#define MyAppURL "https://github.com/zhouyongxin7/X-Game-Toolkit"

[Setup]
AppId={{7F929451-0464-44EA-8521-D948AB1EF89D}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} V{#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}/releases
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
LicenseFile=..\LICENSE
OutputDir=..\build
OutputBaseFilename=XGameToolkit-setup
SetupIconFile=..\src\Assets\XGame.ico
UninstallDisplayIcon={app}\XGameToolkit.exe
UninstallDisplayName={#MyAppName}
Compression=lzma
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesInstallIn64BitMode=x64
MinVersion=10.0
VersionInfoVersion=26.12.6.1

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "chinesesimplified"; MessagesFile: "Languages\ChineseSimplified.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\build\XGameToolkit.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\XGameToolkit.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\NOTICE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\Uninstall-Rtss.ps1"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\XGameToolkit.exe"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\XGameToolkit.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\XGameToolkit.exe"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent
