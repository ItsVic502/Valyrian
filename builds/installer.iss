; Inno Setup script for Valyrian Language 1.0.0
; Requires Inno Setup on the build machine (https://jrsoftware.org/isdl.php).

#define AppName "Valyrian Language"
#define AppVersion "1.0.0"
#define AppPublisher "Valyrian Team"
#define AppURL "https://github.com/ItsVic502/Valyrian"
#define AppExeName "valyrian.exe"

[Setup]
; Unique application identifier.
AppId={{8E3A9F12-7B4C-4D2E-8F1A-6C2D9E4F7B3A}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppURL}
AppSupportURL={#AppURL}
AppUpdatesURL={#AppURL}
DefaultDirName={autopf}\Valyrian
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
; Administrator privileges are required to update the system PATH.
PrivilegesRequired=admin
OutputDir=output
OutputBaseFilename=Valyrian-v1.0.0-Setup
Compression=lzma
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Files]
; Copy the portable publish output to the installation directory.
Source: "portable\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{group}\Uninstall {#AppName}"; Filename: "{uninstallexe}"

[Registry]
; Automatically add the installation directory to the Windows system PATH.
Root: HKLM; Subkey: "SYSTEM\CurrentControlSet\Control\Session Manager\Environment"; \
    ValueType: expandsz; ValueName: "Path"; ValueData: "{olddata};{app}"; \
    Check: NeedsAddPath(ExpandConstant('{app}'))

[Code]
// Check whether the directory is already in PATH to avoid duplicates.
function NeedsAddPath(Param: string): boolean;
var
  OrigPath: string;
begin
  if RegQueryStringValue(HKEY_LOCAL_MACHINE,
    'SYSTEM\CurrentControlSet\Control\Session Manager\Environment',
    'Path', OrigPath) then
  begin
    Result := Pos(';' + Param + ';', ';' + OrigPath + ';') = 0;
  end else
    Result := True;
end;

// Remove the installation directory from PATH when uninstalling.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Path: string;
  AppDir: string;
  P: integer;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    if RegQueryStringValue(HKEY_LOCAL_MACHINE,
      'SYSTEM\CurrentControlSet\Control\Session Manager\Environment',
      'Path', Path) then
    begin
      AppDir := ExpandConstant('{app}');
      P := Pos(';' + AppDir, Path);
      if P > 0 then
      begin
        Delete(Path, P, Length(AppDir) + 1);
        RegWriteStringValue(HKEY_LOCAL_MACHINE,
          'SYSTEM\CurrentControlSet\Control\Session Manager\Environment',
          'Path', Path);
      end;
    end;
  end;
end;