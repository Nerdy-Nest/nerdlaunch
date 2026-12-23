; NerdLaunch installer (Inno Setup 6 or 7).
;
; Per-user: installs to %LOCALAPPDATA%\Programs\NerdLaunch and never asks for
; admin rights. Uninstalling removes the app and its "Start with Windows" entry,
; and asks before deleting the user's keys and settings.
;
; Build from the repo root, after scripts\publish.ps1 (or use scripts\package.ps1):
;   ISCC /DArch=x64 /DVersion=1.0.0 installer\nerdlaunch.iss

#ifndef Arch
  #define Arch "x64"
#endif
#ifndef Version
  #define Version "1.0.0"
#endif

#define SourceDir "..\artifacts\publish\win-" + Arch

[Setup]
; Never change AppId: Windows uses it to find the installed copy for upgrades.
AppId={{AF807BDF-5ACD-4D9E-8590-6E4CA1085822}
AppName=NerdLaunch
AppVersion={#Version}
AppVerName=NerdLaunch {#Version}
AppPublisher=Nerdy Nest
AppPublisherURL=https://nerdy-nest.com
AppSupportURL=https://github.com/Nerdy-Nest/nerdlaunch
VersionInfoVersion={#Version}

; Per user, no admin prompt: {userpf} is %LOCALAPPDATA%\Programs.
PrivilegesRequired=lowest
DefaultDirName={userpf}\NerdLaunch
DisableProgramGroupPage=yes
DisableDirPage=yes
; No licence page: MIT doesn't ask for agreement, and LICENSE.txt is installed
; with the app. The wizard is then two pages, Install and Finish. DisableReadyPage
; isn't used: Inno Setup ignores it when Ready to Install is the first page.

; Windows 10 22H2 or later.
MinVersion=10.0.19045
#if Arch == "arm64"
ArchitecturesAllowed=arm64
ArchitecturesInstallIn64BitMode=arm64
#else
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#endif

SetupIconFile=..\assets\logo\nerdlaunch.ico
UninstallDisplayIcon={app}\NerdLaunch.Settings.exe
UninstallDisplayName=NerdLaunch
WizardStyle=modern
OutputDir=..\artifacts\release
OutputBaseFilename=NerdLaunch-{#Version}-Setup-{#Arch}
Compression=lzma2/max
SolidCompression=yes

; The [Code] below closes NerdLaunch itself, more gently than Restart Manager would.
CloseApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
english.StartAgent=Start NerdLaunch
english.OpenSettings=Open NerdLaunch settings
english.DeleteSettings=Also delete your NerdLaunch keys and settings?%n%nThey are kept in %1.%n%nChoose No to keep them, for example if you will install NerdLaunch again.

[InstallDelete]
; 1.0.0 shipped the settings app with its own copy of the .NET runtime, and with
; WebView2. Both programs are Native AOT now, so on an upgrade these files would
; be left behind unused (System.Net.Http.dll among them). Removed before [Files]
; copies the new ones.
Type: files; Name: "{app}\System.dll"
Type: files; Name: "{app}\System.*.dll"
Type: files; Name: "{app}\Microsoft.CSharp.dll"
Type: files; Name: "{app}\Microsoft.VisualBasic*.dll"
Type: files; Name: "{app}\Microsoft.Win32.*.dll"
Type: files; Name: "{app}\Microsoft.DiaSymReader.Native.*.dll"
Type: files; Name: "{app}\mscor*.dll"
Type: files; Name: "{app}\netstandard.dll"
Type: files; Name: "{app}\WindowsBase.dll"
Type: files; Name: "{app}\coreclr.dll"
Type: files; Name: "{app}\clr*.dll"
Type: files; Name: "{app}\hostfxr.dll"
Type: files; Name: "{app}\hostpolicy.dll"
Type: files; Name: "{app}\createdump.exe"
Type: files; Name: "{app}\msquic.dll"
Type: files; Name: "{app}\WinRT.Runtime.dll"
Type: files; Name: "{app}\Microsoft.Windows.SDK.NET.dll"
Type: files; Name: "{app}\Microsoft.WinUI.dll"
Type: files; Name: "{app}\*.Projection.dll"
Type: files; Name: "{app}\Microsoft.WindowsAppRuntime.Bootstrap.Net.dll"
Type: files; Name: "{app}\CommunityToolkit.Mvvm.dll"
Type: files; Name: "{app}\NerdLaunch.Core.dll"
Type: files; Name: "{app}\NerdLaunch.Windows.dll"
Type: files; Name: "{app}\NerdLaunch.Settings.dll"
Type: files; Name: "{app}\NerdLaunch.Settings.deps.json"
Type: files; Name: "{app}\NerdLaunch.Settings.runtimeconfig.json"
Type: files; Name: "{app}\WebView2Loader.dll"
Type: files; Name: "{app}\Microsoft.Web.WebView2.Core.dll"
Type: files; Name: "{app}\Microsoft.UI.Xaml\Assets\map.html"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
; The Start menu entry opens the settings window; the tray agent is started from there or at sign-in.
Name: "{autoprograms}\NerdLaunch"; Filename: "{app}\NerdLaunch.Settings.exe"

[Registry]
; Creates nothing. Removes the "Start with Windows" value on uninstall, if the user turned it on.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "NerdLaunch"; ValueType: none; Flags: uninsdeletevalue dontcreatekey

[Run]
Filename: "{app}\NerdLaunch.exe"; Description: "{cm:StartAgent}"; Flags: nowait postinstall
Filename: "{app}\NerdLaunch.Settings.exe"; Description: "{cm:OpenSettings}"; Flags: nowait postinstall

[Code]
const
  WM_CLOSE = $0010;

{ Asks the tray agent and the settings window to close, so their files can be
  replaced or removed and the tray icon doesn't linger. }
procedure CloseNerdLaunch();
var
  Agent: HWND;
  ResultCode: Integer;
  Waited: Integer;
begin
  Agent := FindWindowByClassName('NerdLaunch.Agent');
  if Agent <> 0 then
  begin
    PostMessage(Agent, WM_CLOSE, 0, 0);
    Waited := 0;
    while (FindWindowByClassName('NerdLaunch.Agent') <> 0) and (Waited < 5000) do
    begin
      Sleep(100);
      Waited := Waited + 100;
    end;
  end;

  { Without /F, taskkill asks the window to close, like clicking its X. }
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/IM NerdLaunch.Settings.exe', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  CloseNerdLaunch();
  Result := '';
end;

function InitializeUninstall(): Boolean;
begin
  CloseNerdLaunch();
  Result := True;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  SettingsDir: String;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    SettingsDir := ExpandConstant('{userappdata}\NerdyNest\NerdLaunch');
    { A silent uninstall keeps the settings (the default answer is No). }
    if DirExists(SettingsDir) and
       (SuppressibleMsgBox(FmtMessage(CustomMessage('DeleteSettings'), [SettingsDir]),
          mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES) then
    begin
      DelTree(SettingsDir, True, True, True);
      { Removes the NerdyNest folder too, but only if nothing else is in it. }
      RemoveDir(ExpandConstant('{userappdata}\NerdyNest'));
    end;
  end;
end;
