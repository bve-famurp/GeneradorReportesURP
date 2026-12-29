param(
    [switch]$IncludeLocalBranding
)

$ErrorActionPreference = "Stop"
$root = Resolve-Path (Join-Path $PSScriptRoot "..")
$proj = Join-Path $root "src\GeneradorReportesURP\GeneradorReportesURP.csproj"
$pubDir = Join-Path $root "publish\GeneradorReportesURP"
$issPath = Join-Path $root "installer\GeneradorReportesURP.iss"

Write-Host "1/2 Compilando publicacion win-x64..." -ForegroundColor Green
dotnet publish $proj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o $pubDir
if ($LASTEXITCODE -ne 0) { throw "Error en dotnet publish." }

$isccCandidates = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
)
$iscc = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) {
    throw "No se encontro Inno Setup 6 (ISCC.exe). Instalelo con: winget install JRSoftware.InnoSetup"
}

Write-Host "2/2 Generando instalador unico con Inno Setup..." -ForegroundColor Green
$argsList = @("/DSourcePublishDir=$pubDir")
if ($IncludeLocalBranding) { $argsList += "/DIncludeLocalBranding=1" }
$argsList += $issPath

& $iscc @argsList
if ($LASTEXITCODE -ne 0) { throw "Error al compilar el instalador Inno Setup." }

Write-Host "Instalador generado correctamente en: $(Join-Path $root 'dist')" -ForegroundColor Cyan
