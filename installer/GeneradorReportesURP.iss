#define MyAppName "Generador de Reportes de Bases de Datos"
#define MyAppShortName "GeneradorReportesURP"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Biblioteca Especializada"
#define MyAppExeName "GeneradorReportesURP.exe"
#ifndef SourcePublishDir
  #define SourcePublishDir "..\publish\GeneradorReportesURP"
#endif

[Setup]
AppId={{8E4C1B62-4F9A-4D2B-A7E5-3C9B2F1D8E64}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppShortName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist
OutputBaseFilename=Setup_{#MyAppShortName}_v{#MyAppVersion}
SetupIconFile=..\src\GeneradorReportesURP\Assets\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "Crear un acceso directo en el Escritorio"; GroupDescription: "Accesos directos:"

[Files]
Source: "{#SourcePublishDir}\*"; DestDir: "{app}"; Excludes: "config.json,branding\*"; Flags: ignoreversion recursesubdirs createallsubdirs
#ifdef IncludeLocalBranding
Source: "{#SourcePublishDir}\branding\*"; DestDir: "{app}\branding"; Flags: ignoreversion recursesubdirs createallsubdirs skipifsourcedoesntexist
#endif

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Desinstalar {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Ejecutar {#MyAppName}"; Flags: nowait postinstall skipifsilent
