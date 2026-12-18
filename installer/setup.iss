; Inno Setup installation script for Valyrian

[Setup]
AppName=Valyrian Compiler
AppVersion=1.2
AppPublisher=ItsVic502
AppPublisherURL=https://github.com/ItsVic502/Valyrian
DefaultDirName={autopf}\Valyrian
DefaultGroupName=Valyrian
DisableProgramGroupPage=yes
OutputDir=Output
OutputBaseFilename=Valyrian-Setup-v1.2
Compression=lzma
SolidCompression=yes
PrivilegesRequired=lowest

[Files]
; Include all files generated in the .NET publish directory
Source: "..\src\Valyrian.Cli\bin\Release\net8.0\win-x64\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
; Start menu shortcut
Name: "{group}\Valyrian"; Filename: "{app}\Valyrian.exe"
Name: "{group}\Uninstall Valyrian"; Filename: "{uninstallexe}"

; Desktop shortcut
Name: "{autodesktop}\Valyrian"; Filename: "{app}\Valyrian.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Run]
; Optionally launch the application at the end of installation
Filename: "{app}\Valyrian.exe"; Description: "{cm:LaunchProgram,Valyrian}"; Flags: nowait postinstall skipifsilent