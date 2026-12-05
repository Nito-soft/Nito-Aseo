; ============================================================
;  Instalador de Nito-Aseo (Inno Setup 6)
;  Se compila con Publicar-beta.ps1, que le pasa la versión:
;    ISCC.exe /DAppVersion=1.0.0-beta.1 instalador\NitoAseo.iss
;  - Sin permisos de administrador: se instala solo para el usuario actual,
;    en %LOCALAPPDATA%\Programs\Nito-Aseo.
;  - Aparece en Configuración › Aplicaciones como «Nito-Aseo».
;  - Al actualizar, cierra la app si está abierta y conserva los ajustes.
; ============================================================

#ifndef AppVersion
  #define AppVersion "0.0.0-dev"
#endif
#define AppName "Nito-Aseo"
#define AppExe "NitoAseo.exe"
#define Source "..\Programa"

[Setup]
; ¡No cambiar nunca! Identifica la app para actualizar y desinstalar.
AppId={{6F3B2C1E-8D4A-4E7B-9C21-5A0E7D3F9B42}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Nito-soft
AppPublisherURL=https://github.com/Nito-soft
AppSupportURL=https://github.com/Nito-soft/Nito-Aseo/issues
AppUpdatesURL=https://github.com/Nito-soft/Nito-Aseo/releases
AppCopyright=© 2026 Nito-soft
VersionInfoVersion=1.0.0.0
VersionInfoProductTextVersion={#AppVersion}

PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\{#AppName}
DisableDirPage=yes
DisableProgramGroupPage=yes
DefaultGroupName={#AppName}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763

; El nombre exacto «Nito-Aseo» es el que la app reconoce como «ESTA APP» en Programas.
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#AppExe}
SetupIconFile=..\src\NitoAseo\Assets\NitoAseo.ico
LicenseFile=..\src\NitoAseo\Legal\LICENCIA.txt

CloseApplications=yes
RestartApplications=no
WizardStyle=modern
Compression=lzma2/ultra64
SolidCompression=yes
OutputDir=..\Publicacion
OutputBaseFilename=NitoAseo-Setup-{#AppVersion}

[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "Crear un acceso directo en el Escritorio"; GroupDescription: "Accesos directos:"

[Files]
Source: "{#Source}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Source}\Assets\Fonts\OFL-ChakraPetch.txt"; DestDir: "{app}\Assets\Fonts"; Flags: ignoreversion
Source: "{#Source}\Legal\*.txt"; DestDir: "{app}\Legal"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "Abrir Nito-Aseo ahora"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; DLL nativas que el .exe autocontenido extrae la primera vez (carpeta con nuestro nombre exacto).
Type: filesandordirs; Name: "{localappdata}\Temp\.net\NitoAseo"

[Code]
// Al desinstalar: pregunta si también se borran los ajustes y los respaldos del registro.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Settings: String;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    Settings := ExpandConstant('{localappdata}\Nito-Aseo');
    if DirExists(Settings) and not UninstallSilent() then
      if MsgBox('¿Borrar también tus ajustes y los respaldos del registro de Nito-Aseo?' + #13#10#13#10 +
                'Carpeta: ' + Settings + #13#10#13#10 +
                'Elige «No» si piensas volver a instalarla.', mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
        DelTree(Settings, True, True, True);
  end;
end;
