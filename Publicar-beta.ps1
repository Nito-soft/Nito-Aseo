# ============================================================
#  Publicar-beta.ps1 — prepara una versión de Nito-Aseo para compartir
#
#  Uso (PowerShell, en la carpeta del proyecto):
#    .\Publicar-beta.ps1
#
#  Hace, en orden:
#   1. Publica UN .exe autocontenido (no necesita .NET instalado) en Programa\
#   2. Lo firma, SOLO si hay certificado configurado (ver README › Firma digital)
#   3. Crea el instalador con Inno Setup en Publicacion\
#   4. Crea también un .zip portable y el archivo SHA256SUMS.txt
#  No borra nada fuera de Programa\ y Publicacion\.
# ============================================================
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$project = Join-Path $root 'src\NitoAseo\NitoAseo.csproj'
$programa = Join-Path $root 'Programa'
$salida = Join-Path $root 'Publicacion'

[xml]$csproj = Get-Content $project -Encoding UTF8
$version = @($csproj.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ })[0]
if (-not $version) { throw 'No encuentro <Version> en NitoAseo.csproj.' }
Write-Host "== Nito-Aseo $version ==" -ForegroundColor Green

# 1. Publicar (Release ya activa: autocontenido, un solo archivo, win-x64)
Write-Host '1/4 Publicando el .exe autocontenido...'
dotnet publish $project -c Release -o $programa
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish falló.' }

# 2. Firma opcional con un certificado instalado en Windows (huella SHA1 en NITOASEO_CERT_SHA1)
function Find-SignTool {
    $kits = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
    if (Test-Path $kits) {
        Get-ChildItem $kits -Recurse -Filter signtool.exe -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -match '\\x64\\' } | Sort-Object FullName -Descending |
            Select-Object -First 1 -ExpandProperty FullName
    }
}
function Sign-File([string]$file) {
    if (-not $env:NITOASEO_CERT_SHA1) { return }
    $signtool = Find-SignTool
    if (-not $signtool) { throw 'Hay certificado configurado pero no encuentro signtool.exe (Windows SDK).' }
    & $signtool sign /fd SHA256 /tr 'http://timestamp.digicert.com' /td SHA256 /sha1 $env:NITOASEO_CERT_SHA1 $file
    if ($LASTEXITCODE -ne 0) { throw "No se pudo firmar $file" }
}
if ($env:NITOASEO_CERT_SHA1) { Write-Host '2/4 Firmando NitoAseo.exe...'; Sign-File (Join-Path $programa 'NitoAseo.exe') }
else { Write-Host '2/4 Sin certificado: se publica SIN firma (Windows mostrará SmartScreen).' -ForegroundColor Yellow }

# 3. Instalador
New-Item -ItemType Directory -Force $salida | Out-Null
$iscc = @(
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'No encuentro Inno Setup 6. Instálalo con: winget install JRSoftware.InnoSetup' }
Write-Host '3/4 Creando el instalador...'
& $iscc /Q "/DAppVersion=$version" (Join-Path $root 'instalador\NitoAseo.iss')
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup falló.' }
$setup = Join-Path $salida "NitoAseo-Setup-$version.exe"
Sign-File $setup

# 4. Zip portable + sumas SHA256
Write-Host '4/4 Creando el zip portable y SHA256SUMS.txt...'
$zip = Join-Path $salida "NitoAseo-portable-$version.zip"
Compress-Archive -Path (Join-Path $programa '*') -DestinationPath $zip -Force
$sums = foreach ($f in @($setup, $zip)) {
    '{0}  {1}' -f (Get-FileHash $f -Algorithm SHA256).Hash.ToLowerInvariant(), (Split-Path $f -Leaf)
}
Set-Content -Path (Join-Path $salida 'SHA256SUMS.txt') -Value $sums -Encoding ASCII

Write-Host ''
Write-Host 'Listo. Archivos para GitHub Releases:' -ForegroundColor Green
Get-ChildItem $salida | Where-Object { $_.Name -like "*$version*" -or $_.Name -eq 'SHA256SUMS.txt' } |
    ForEach-Object { '  {0}  ({1:N1} MB)' -f $_.Name, ($_.Length / 1MB) }
Write-Host "Etiqueta de la versión en GitHub: v$version"
