; Per-user installer for Edifier MR Volume: Inno Setup 6, no admin. Installs the
; self-contained app (what the release zip holds) to %LOCALAPPDATA%\Programs\EdifierMrVolume,
; the same folder tools\install.ps1 uses, so either one upgrades the other.
;
;   iscc /DAppVersion=1.1.0 /DArch=x64 /DSourceDir=..\..\artifacts\publish\win-x64 packaging\inno\edifier-mr-volume.iss
;   (/DArch=arm64 with ...\publish\win-arm64 for the ARM64 installer)
;
; Silent: edifier-mr-volume-vX.Y.Z-win-x64-setup.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART
;         [/TASKS="autostart" | /TASKS=""] [/NOLAUNCH] [/LOG="file"]
;         Without /TASKS an upgrade keeps Start with Windows as it is.
; /NOLAUNCH skips starting the app after a silent install (used by CI).

#ifndef AppVersion
  #error Pass /DAppVersion=X.Y.Z
#endif
; x64 or arm64: which build the installer holds. The x64 one also installs on Arm PCs
; (Windows runs it through emulation); the arm64 one only there, natively.
#ifndef Arch
  #define Arch "x64"
#endif
#ifndef SourceDir
  #define SourceDir "..\..\artifacts\publish\win-" + Arch
#endif
; The release tag for the file name (v1.1.0, or v1.1.0-rc.1 for a pre-release);
; AppVersion stays the plain X.Y.Z that Windows' version fields need.
#ifndef FileTag
  #define FileTag "v" + AppVersion
#endif

[Setup]
AppId={{2C8E5984-B80D-4BC3-9745-2825F775DE75}
AppName=Edifier MR Volume
AppVersion={#AppVersion}
AppVerName=Edifier MR Volume {#AppVersion}
AppPublisher=tomcoolpxl
AppPublisherURL=https://github.com/tomcoolpxl/edifier-mr-volume
AppSupportURL=https://github.com/tomcoolpxl/edifier-mr-volume/issues
AppUpdatesURL=https://github.com/tomcoolpxl/edifier-mr-volume/releases
VersionInfoVersion={#AppVersion}
VersionInfoDescription=Edifier MR Volume setup: the hardware volume of Edifier MR studio monitors in the notification area
DefaultDirName={localappdata}\Programs\EdifierMrVolume
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
#if Arch == "arm64"
ArchitecturesAllowed=arm64
ArchitecturesInstallIn64BitMode=arm64
#else
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#endif
; Windows 10 2004, as the app itself requires.
MinVersion=10.0.19041
LicenseFile={#SourceDir}\LICENSE
SetupIconFile=..\..\src\EdifierMrVolume\Assets\app.ico
UninstallDisplayIcon={app}\EdifierMrVolume.exe
UninstallDisplayName=Edifier MR Volume
OutputDir=..\..\artifacts\installer
OutputBaseFilename=edifier-mr-volume-{#FileTag}-win-{#Arch}-setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; The running app is asked to exit cleanly in [Code] (it releases the speaker's Bluetooth
; link right away), so the Restart Manager has nothing left to close.
CloseApplications=no
RestartApplications=no
UsePreviousTasks=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "autostart"; Description: "Start Edifier MR Volume when I sign in to Windows"

[InstallDelete]
; A clean copy every time, so files a newer version dropped don't linger.
Type: filesandordirs; Name: "{app}\*"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userprograms}\Edifier MR Volume"; Filename: "{app}\EdifierMrVolume.exe"; WorkingDir: "{app}"; Comment: "Edifier MR studio monitor volume in the notification area"

[Registry]
; The same value the app's own "Start with Windows" menu item writes.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "EdifierMrVolume"; ValueData: """{app}\EdifierMrVolume.exe"""; Tasks: autostart

[Run]
Filename: "{app}\EdifierMrVolume.exe"; Description: "Start Edifier MR Volume"; Flags: postinstall nowait skipifsilent
; After a silent upgrade, start it again unless /NOLAUNCH was given.
Filename: "{app}\EdifierMrVolume.exe"; Flags: nowait skipifnotsilent; Check: LaunchAfterSilentInstall

[UninstallDelete]
Type: filesandordirs; Name: "{app}"

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  // How long a running copy gets to exit: it lets go of the speaker first.
  ExitWaitMs = 45000;

var
  AutostartTicked: Boolean;

function LaunchAfterSilentInstall: Boolean;
var
  I: Integer;
begin
  Result := True;
  for I := 1 to ParamCount do
    if CompareText(ParamStr(I), '/NOLAUNCH') = 0 then
      Result := False;
end;

function ParamGiven(Name: String): Boolean;
var
  I: Integer;
begin
  Result := False;
  for I := 1 to ParamCount do
    if Pos(Name, Uppercase(ParamStr(I))) = 1 then
      Result := True;
end;

// "Start with Windows" points at this copy.
function AutostartIsOn: Boolean;
var
  Value: String;
begin
  Result := RegQueryStringValue(HKCU, RunKey, 'EdifierMrVolume', Value) and
    (Pos(Lowercase(ExpandConstant('{app}\EdifierMrVolume.exe')), Lowercase(Value)) > 0);
end;

// An upgrade keeps "Start with Windows" as it is now: it may have been changed in the app since
// the last install, whose tick Setup would otherwise repeat. Also called in a silent install.
procedure CurPageChanged(CurPageID: Integer);
begin
  if (CurPageID = wpSelectTasks) and not AutostartTicked then
  begin
    AutostartTicked := True; // once: coming back to the page keeps what was ticked there
    if FileExists(ExpandConstant('{app}\EdifierMrVolume.exe')) and
       not ParamGiven('/TASKS=') and not ParamGiven('/MERGETASKS=') then
    begin
      if AutostartIsOn then
        WizardSelectTasks('autostart')
      else
        WizardSelectTasks('!autostart');
      Log('Upgrade: Start with Windows stays as it is.');
    end;
  end;
end;

// Whether a copy started from this install folder is running: 1 yes, 0 no, -1 if Windows can't
// say. "--exit" reaches any running copy, so without this check installing or uninstalling here
// would also close a copy that runs from somewhere else (Scoop, a portable zip).
function RunningFromHere: Integer;
var
  Locator, Service, Processes, Process: Variant;
  I: Integer;
  AppDir, Path: String;
begin
  Result := 0;
  AppDir := Lowercase(AddBackslash(ExpandConstant('{app}')));
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    Processes := Service.ExecQuery('SELECT ExecutablePath FROM Win32_Process WHERE Name = ''EdifierMrVolume.exe''');
    for I := 0 to Processes.Count - 1 do
    begin
      Process := Processes.ItemIndex(I);
      if not VarIsNull(Process.ExecutablePath) then
      begin
        Path := Process.ExecutablePath;
        if Pos(AppDir, Lowercase(Path)) = 1 then
          Result := 1;
      end;
    end;
  except
    Log('Could not list running processes.');
    Result := -1;
  end;
end;

// Asks a running copy installed here to exit cleanly ("--exit" signals it and returns at
// once) and waits until it is gone. False if it is still there after ExitWaitMs.
function CloseRunningApp: Boolean;
var
  Exe: String;
  ResultCode, Running, Waited: Integer;
begin
  Result := True;
  Exe := ExpandConstant('{app}\EdifierMrVolume.exe');
  if not FileExists(Exe) then
    Exit;
  Running := RunningFromHere;
  if Running = 0 then
    Exit;
  Log('Asking the running app to exit: ' + Exe + ' --exit');
  Exec(Exe, '--exit', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Waited := 0;
  while (Running = 1) and (Waited < ExitWaitMs) do
  begin
    Sleep(500);
    Waited := Waited + 500;
    Running := RunningFromHere;
  end;
  if Running = -1 then
    Sleep(3000); // can't see it go: give it the time it normally needs
  Result := Running <> 1;
end;

// Before anything is deleted or copied: with the app still running, only part of it could be.
function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  if CloseRunningApp then
    Result := ''
  else
    Result := 'Edifier MR Volume is still running, so nothing was changed. Choose Exit in the menu of its number in the notification area, then run Setup again.';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    CloseRunningApp;
    // Remove "Start with Windows" only when it points at this copy.
    if AutostartIsOn then
      RegDeleteValue(HKCU, RunKey, 'EdifierMrVolume');
  end;
end;
