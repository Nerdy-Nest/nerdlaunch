; NerdLaunch installer (Inno Setup 6 or 7).
;
; Per-user: installs to %LOCALAPPDATA%\Programs\NerdLaunch, or another folder the
; user picks, and never asks for admin rights. Uninstalling removes the app and its "Start with Windows" entry,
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
; The wizard is two pages. A first install shows the folder page, whose button is
; Install (see CurPageChanged), then Finish. An upgrade goes to the folder NerdLaunch
; is already in without asking, so it shows Ready to Install, then Finish: Inno Setup
; ignores DisableReadyPage when no page came before that one.
; No licence page: MIT doesn't ask for agreement, and LICENSE.txt is installed.
DisableDirPage=auto
UsePreviousAppDir=yes
DisableReadyPage=yes
; FolderProblem in [Code] checks the folder instead.
DirExistsWarning=no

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

[Messages]
SelectDirBrowseLabel=Choose Install to continue, or Browse to pick another folder.

[CustomMessages]
english.StartAgent=Start NerdLaunch
english.OpenSettings=Open NerdLaunch settings
english.FolderCantWrite=NerdLaunch can't be installed in this folder:%n%n%1%n%nYou don't have permission to change files there, and NerdLaunch never asks for administrator rights. Please choose another folder.
english.FolderPortable=This folder has a portable copy of NerdLaunch in it:%n%n%1%n%nPlease choose another folder. The two copies can be used side by side.
english.FolderNotEmpty=This folder already has other files in it, and NerdLaunch needs a folder of its own:%n%n%1
english.FolderChanged=The folder is now:%n%n%1%n%nChoose Install to use it, or pick another.
english.DeleteSettings=Also delete your NerdLaunch keys and settings?%n%nThey are kept in %1.%n%nChoose No to keep them, for example if you will install NerdLaunch again.

[InstallDelete]
; 1.0.0 shipped the settings app with its own copy of the .NET runtime, and with
; WebView2. Both programs are Native AOT now, so on an upgrade these files would
; be left behind unused (System.Net.Http.dll among them). Removed before [Files]
; copies the new ones, and only from a folder NerdLaunch was already in: some of
; these names could be another program's.
Type: files; Name: "{app}\System.dll"; Check: IsUpgrade
Type: files; Name: "{app}\System.*.dll"; Check: IsUpgrade
Type: files; Name: "{app}\Microsoft.CSharp.dll"; Check: IsUpgrade
Type: files; Name: "{app}\Microsoft.VisualBasic*.dll"; Check: IsUpgrade
Type: files; Name: "{app}\Microsoft.Win32.*.dll"; Check: IsUpgrade
Type: files; Name: "{app}\Microsoft.DiaSymReader.Native.*.dll"; Check: IsUpgrade
Type: files; Name: "{app}\mscor*.dll"; Check: IsUpgrade
Type: files; Name: "{app}\netstandard.dll"; Check: IsUpgrade
Type: files; Name: "{app}\WindowsBase.dll"; Check: IsUpgrade
Type: files; Name: "{app}\coreclr.dll"; Check: IsUpgrade
Type: files; Name: "{app}\clr*.dll"; Check: IsUpgrade
Type: files; Name: "{app}\hostfxr.dll"; Check: IsUpgrade
Type: files; Name: "{app}\hostpolicy.dll"; Check: IsUpgrade
Type: files; Name: "{app}\createdump.exe"; Check: IsUpgrade
Type: files; Name: "{app}\msquic.dll"; Check: IsUpgrade
Type: files; Name: "{app}\WinRT.Runtime.dll"; Check: IsUpgrade
Type: files; Name: "{app}\Microsoft.Windows.SDK.NET.dll"; Check: IsUpgrade
Type: files; Name: "{app}\Microsoft.WinUI.dll"; Check: IsUpgrade
Type: files; Name: "{app}\*.Projection.dll"; Check: IsUpgrade
Type: files; Name: "{app}\Microsoft.WindowsAppRuntime.Bootstrap.Net.dll"; Check: IsUpgrade
Type: files; Name: "{app}\CommunityToolkit.Mvvm.dll"; Check: IsUpgrade
Type: files; Name: "{app}\NerdLaunch.Core.dll"; Check: IsUpgrade
Type: files; Name: "{app}\NerdLaunch.Windows.dll"; Check: IsUpgrade
Type: files; Name: "{app}\NerdLaunch.Settings.dll"; Check: IsUpgrade
Type: files; Name: "{app}\NerdLaunch.Settings.deps.json"; Check: IsUpgrade
Type: files; Name: "{app}\NerdLaunch.Settings.runtimeconfig.json"; Check: IsUpgrade
Type: files; Name: "{app}\WebView2Loader.dll"; Check: IsUpgrade
Type: files; Name: "{app}\Microsoft.Web.WebView2.Core.dll"; Check: IsUpgrade
Type: files; Name: "{app}\Microsoft.UI.Xaml\Assets\map.html"; Check: IsUpgrade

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
  { Where Inno Setup records an installed copy (the AppId above). }
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{AF807BDF-5ACD-4D9E-8590-6E4CA1085822}_is1';

var
  UpgradeFound: Boolean;

{ For [InstallDelete]. Decided once, before any file changes. }
function IsUpgrade(): Boolean;
begin
  Result := UpgradeFound;
end;

{ True if NerdLaunch is in this folder, or was installed there. }
function IsNerdLaunchFolder(Dir: String): Boolean;
var
  Previous: String;
begin
  Result := FileExists(AddBackslash(Dir) + 'NerdLaunch.exe') or
    (RegQueryStringValue(HKEY_CURRENT_USER, UninstallKey, 'Inno Setup: App Path', Previous) and
     (CompareText(RemoveBackslashUnlessRoot(Previous), RemoveBackslashUnlessRoot(Dir)) = 0));
end;

function IsEmptyFolder(Dir: String): Boolean;
var
  Found: TFindRec;
begin
  Result := True;
  if FindFirst(AddBackslash(Dir) + '*', Found) then
  try
    repeat
      if (Found.Name <> '.') and (Found.Name <> '..') then
        Result := False;
    until not Result or not FindNext(Found);
  finally
    FindClose(Found);
  end;
end;

{ Tries it, by making a file in the folder, or if the folder doesn't exist yet, a
  folder in the nearest one that does. Leaves nothing behind. }
function CanWriteTo(Dir: String): Boolean;
var
  Existing, Parent, Test: String;
begin
  Existing := RemoveBackslashUnlessRoot(Dir);
  while not DirExists(Existing) do
  begin
    Parent := ExtractFileDir(Existing);
    if (Parent = '') or (Parent = Existing) then
    begin
      { No such drive. }
      Result := False;
      Exit;
    end;
    Existing := Parent;
  end;

  Test := GenerateUniqueName(Existing, '.tmp');
  if DirExists(Dir) then
    Result := SaveStringToFile(Test, '', False) and DeleteFile(Test)
  else
    Result := CreateDir(Test) and RemoveDir(Test);
end;

{ True if the folder exists and holds something that isn't NerdLaunch. Installing
  there could replace another program's files, and uninstalling remove them. }
function HasOtherFiles(Dir: String): Boolean;
begin
  Result := DirExists(Dir) and not IsNerdLaunchFolder(Dir) and not IsEmptyFolder(Dir);
end;

{ Why NerdLaunch can't be installed in this folder, or '' if it can. }
function FolderProblem(Dir: String): String;
begin
  Result := '';
  if FileExists(AddBackslash(Dir) + 'portable.txt') then
    { The marker would make the installed copy portable. }
    Result := FmtMessage(CustomMessage('FolderPortable'), [Dir])
  else if not CanWriteTo(Dir) then
    Result := FmtMessage(CustomMessage('FolderCantWrite'), [Dir])
  else if HasOtherFiles(Dir) then
    Result := FmtMessage(CustomMessage('FolderNotEmpty'), [Dir]);
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID in [wpSelectDir, wpReady] then
    WizardForm.NextButton.Caption := SetupMessage(msgButtonInstall)
  else if CurPageID = wpFinished then
    WizardForm.NextButton.Caption := SetupMessage(msgButtonFinish)
  else
    WizardForm.NextButton.Caption := SetupMessage(msgButtonNext);
end;

{ Keeps the user on the folder page until the folder can be used. A silent install
  has nobody to ask, so PrepareToInstall stops it instead. }
function NextButtonClick(CurPageID: Integer): Boolean;
var
  Dir, Problem: String;
begin
  Result := True;
  if (CurPageID <> wpSelectDir) or WizardSilent then
    Exit;

  Dir := WizardDirValue;
  if ExtractFileDrive(Dir) = '' then
    { Not a full path. Inno Setup says so itself. }
    Exit;

  Problem := FolderProblem(Dir);
  if Problem <> '' then
  begin
    if CanWriteTo(Dir) and HasOtherFiles(Dir) then
    begin
      Dir := AddBackslash(Dir) + 'NerdLaunch';
      WizardForm.DirEdit.Text := Dir;
      Problem := Problem + #13#10#13#10 + FmtMessage(CustomMessage('FolderChanged'), [Dir]);
    end;
    MsgBox(Problem, mbInformation, MB_OK);
    Result := False;
  end;
end;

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
  Result := FolderProblem(ExpandConstant('{app}'));
  if Result = '' then
  begin
    CloseNerdLaunch();
    UpgradeFound := IsNerdLaunchFolder(ExpandConstant('{app}'));
  end;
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
