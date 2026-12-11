; The Windows installer, made by Inno Setup 6.7.3 on the CI's Windows machine
; (.github/workflows/build.yml):
;
;   ISCC /DVersion=VERSION /DSource=EXPORT /OOUTPUT godot\packaging\SandboxShip.iss
;
; It installs the Windows export for the player alone, without administrator rights, in
; %LOCALAPPDATA%\Programs\Sandbox Ship, with a shortcut in the Start menu and an uninstaller.
; The wizard asks, besides the folder, for the window's mode and the interface's scale, and
; writes them into the player's settings.json at the end, only when no such file exists yet
; and only when an answer differs from the game's own default. The game needs nothing else
; installed on Windows: the engine and .NET travel in the export.
; The player's files (user://: saves, settings, profile, replays, in
; %APPDATA%\Godot\app_userdata\Sandbox Ship) stay when it uninstalls, unless the player asks
; for them to go; a silent uninstall always keeps them.

#ifndef Version
  #define Version "dev"
#endif
#ifndef Source
  #define Source "..\build\windows"
#endif

[Setup]
; The same for every version: a new one installs over the last.
AppId={{B330BCA1-0197-417C-B7D1-3F8B097F656A}
AppName=Sandbox Ship
AppVersion={#Version}
AppPublisher=Augaton
DefaultDirName={autopf}\Sandbox Ship
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputBaseFilename=SandboxShip-{#Version}-windows-x86_64-setup
UninstallDisplayIcon={app}\SandboxShip.exe
UninstallDisplayName=Sandbox Ship
ShowLanguageDialog=auto
WizardStyle=modern
Compression=lzma2
SolidCompression=yes

[Languages]
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[CustomMessages]
fr.Needs=Aucune dépendance à installer : le moteur et .NET sont inclus dans le jeu.
en.Needs=Nothing else to install: the engine and .NET are part of the game.
fr.ModeTitle=Affichage
fr.ModeSub=Comment le jeu s'ouvre-t-il ? Modifiable ensuite dans Options.
fr.ModeHead=Mode d'affichage
fr.ModeWin=Fenêtre
fr.ModeFull=Plein écran
fr.ModeBord=Plein écran sans bordure
fr.ScaleHead=Taille de l'interface
fr.ScaleAuto=Automatique (suit la taille de la fenêtre)
en.ModeTitle=Display
en.ModeSub=How should the game open? You can change it later in Options.
en.ModeHead=Display mode
en.ModeWin=Windowed
en.ModeFull=Fullscreen
en.ModeBord=Borderless fullscreen
en.ScaleHead=Interface size
en.ScaleAuto=Automatic (follows the window's size)
fr.DeleteSaves=Effacer aussi les sauvegardes, les réglages, le profil et les rediffusions de Sandbox Ship ?%n%nSinon, ils restent pour une prochaine installation.
en.DeleteSaves=Also delete Sandbox Ship's saves, settings, profile and replays?%n%nOtherwise they stay for a later install.

[InstallDelete]
; The data of the version installed before: what the new one no longer has goes with it.
Type: filesandordirs; Name: "{app}\data_Game_windows_x86_64"

[Files]
Source: "{#Source}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Sandbox Ship"; Filename: "{app}\SandboxShip.exe"
Name: "{autodesktop}\Sandbox Ship"; Filename: "{app}\SandboxShip.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\SandboxShip.exe"; Description: "{cm:LaunchProgram,Sandbox Ship}"; Flags: nowait postinstall skipifsilent

[Code]
var
  ModePage, ScalePage: TInputOptionWizardPage;

// The scales Sim.InterfaceScale offers, in the order of the page's choices (0 is Automatic).
function ScaleOf(Index: Integer): String;
begin
  case Index of
    1: Result := '0.75';
    2: Result := '0.9';
    3: Result := '1';
    4: Result := '1.1';
    5: Result := '1.25';
    6: Result := '1.5';
  else
    Result := '';
  end;
end;

procedure InitializeWizard;
var
  I: Integer;
  Labels: array[1..6] of String;
begin
  WizardForm.WelcomeLabel2.Caption := WizardForm.WelcomeLabel2.Caption + #13#10#13#10 + CustomMessage('Needs');

  // After the folder: the mode, then the scale.
  ModePage := CreateInputOptionPage(wpSelectDir, CustomMessage('ModeTitle'), CustomMessage('ModeSub'),
    CustomMessage('ModeHead'), True, False);
  ModePage.Add(CustomMessage('ModeWin'));
  ModePage.Add(CustomMessage('ModeFull'));
  ModePage.Add(CustomMessage('ModeBord'));
  ModePage.SelectedValueIndex := 0;

  ScalePage := CreateInputOptionPage(ModePage.ID, CustomMessage('ModeTitle'), CustomMessage('ModeSub'),
    CustomMessage('ScaleHead'), True, False);
  ScalePage.Add(CustomMessage('ScaleAuto'));
  Labels[1] := '75 %'; Labels[2] := '90 %'; Labels[3] := '100 %';
  Labels[4] := '110 %'; Labels[5] := '125 %'; Labels[6] := '150 %';
  for I := 1 to 6 do ScalePage.Add(Labels[I]);
  ScalePage.SelectedValueIndex := 0;
end;

// The game's own settings file, left alone when there is one (a player coming back keeps theirs).
procedure CurStepChanged(CurStep: TSetupStep);
var
  Dir, Json: String;
begin
  if CurStep <> ssPostInstall then Exit;
  if (ModePage.SelectedValueIndex = 0) and (ScalePage.SelectedValueIndex = 0) then Exit;
  Dir := ExpandConstant('{userappdata}\Godot\app_userdata\Sandbox Ship');
  if FileExists(Dir + '\settings.json') then Exit;
  // Display: 0 windowed, 1 fullscreen, 2 borderless (Core.DisplayMode); UiScaleChosen keeps Auto otherwise.
  Json := '{"Display":' + IntToStr(ModePage.SelectedValueIndex);
  if ScalePage.SelectedValueIndex > 0 then
    Json := Json + ',"UiScale":' + ScaleOf(ScalePage.SelectedValueIndex) + ',"UiScaleChosen":true';
  Json := Json + '}';
  ForceDirectories(Dir);
  SaveStringToFile(Dir + '\settings.json', Json, False);
end;

// Once the game is gone, its player's files too if asked; never in a silent uninstall.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Saves: String;
begin
  if (CurUninstallStep = usPostUninstall) and not UninstallSilent then
  begin
    Saves := ExpandConstant('{userappdata}\Godot\app_userdata\Sandbox Ship');
    if DirExists(Saves) then
      if MsgBox(CustomMessage('DeleteSaves'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
        DelTree(Saves, True, True, True);
  end;
end;
