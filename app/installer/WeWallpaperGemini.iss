; Makes Output\WeWallpaperGemini-Setup-<version>.exe from the published app. In the root of the repo, run:
;   dotnet publish app/src/WeWallpaperGemini -c Release -r win-x64 --self-contained
;   ISCC app\installer\WeWallpaperGemini.iss
#define Published "..\src\WeWallpaperGemini\bin\Release\net10.0-windows\win-x64\publish"
; The file has version 0.1.0.0, without the last number it is 0.1.0.
#define Version RemoveFileExt(GetVersionNumbersString(Published + "\WeWallpaperGemini.exe"))
#define Page "https://github.com/GiaoShou66/we-wallpaper-gemini"

[Setup]
; Never change AppId. An update finds the installed app with it.
AppId=WeWallpaperGemini
AppName=WeWallpaper for Gemini
AppVersion={#Version}
AppPublisher=GiaoShou66
AppPublisherURL={#Page}
AppUpdatesURL={#Page}/releases/latest
VersionInfoVersion={#Version}
OutputBaseFilename=WeWallpaperGemini-Setup-{#Version}
SetupIconFile=..\src\WeWallpaperGemini\WeWallpaperGemini.ico
UninstallDisplayIcon={app}\WeWallpaperGemini.exe
WizardStyle=modern
SolidCompression=yes
; No admin rights. The app is only for this user.
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\WeWallpaperGemini
DisableDirPage=yes
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Files]
Source: "{#Published}\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{autoprograms}\WeWallpaper for Gemini"; Filename: "{app}\WeWallpaperGemini.exe"

[Run]
; After an update the app goes on in the tray. After the first installation its window opens.
Filename: "{app}\WeWallpaperGemini.exe"; Parameters: "--tray"; Flags: nowait; Check: WasRunning
Filename: "{app}\WeWallpaperGemini.exe"; Description: "Start WeWallpaper for Gemini"; Flags: nowait postinstall skipifsilent; Check: not WasRunning

[UninstallRun]
Filename: "{app}\WeWallpaperGemini.exe"; Parameters: "--cleanup"; RunOnceId: "Cleanup"

[Code]
var
  IsUpdateOfRunningApp: Boolean;

function WasRunning: Boolean;
begin
  Result := IsUpdateOfRunningApp;
end;

// Windows locks the files of a running app, so the old copy must stop first. It also repairs the Gemini window.
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ExitCode: Integer;
begin
  IsUpdateOfRunningApp := CheckForMutexes('Local\WeWallpaperGemini');
  Exec(ExpandConstant('{app}\WeWallpaperGemini.exe'), '--restore', '', SW_HIDE, ewWaitUntilTerminated, ExitCode);
  Result := '';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Folder: String;
begin
  if CurUninstallStep <> usPostUninstall then
    Exit;
  Folder := ExpandConstant('{%USERPROFILE}\.we-wallpaper-gemini');
  if SuppressibleMsgBox('Delete your WeWallpaper for Gemini settings too?', mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) <> IDYES then
    Exit;
  DeleteFile(Folder + '\settings.json');
  DeleteFile(Folder + '\settings.damaged.json');
  DeleteFile(Folder + '\WeWallpaperGemini.log');
  RemoveDir(Folder); // only when it is empty
end;
