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
AppSupportURL=https://github.com/nerdy-nest/nerdlaunch
VersionInfoVersion={#Version}

; Per user, no admin prompt: {userpf} is %LOCALAPPDATA%\Programs.
PrivilegesRequired=lowest
DefaultDirName={userpf}\NerdLaunch
DisableProgramGroupPage=yes
DisableDirPage=yes

; Windows 10 22H2 or later.
MinVersion=10.0.19045
#if Arch == "arm64"
ArchitecturesAllowed=arm64
ArchitecturesInstallIn64BitMode=arm64
#else
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#endif

LicenseFile=..\LICENSE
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
