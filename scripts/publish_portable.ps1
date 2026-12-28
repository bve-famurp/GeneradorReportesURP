param(
    [string]$OutputDir = "$PSScriptRoot\..\publish\GeneradorReportesURP"
)

$ErrorActionPreference = "Stop"
$proj = Join-Path $PSScriptRoot "..\src\GeneradorReportesURP\GeneradorReportesURP.csproj"

Write-Host "Compilando paquete portable win-x64 (.NET 10 self-contained)..." -ForegroundColor Green
dotnet publish $proj `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=false `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -o $OutputDir

if ($LASTEXITCODE -ne 0) {
    throw "Error al publicar la aplicacion."
}

# Copiar configuracion local y logo institucional si existen (fuera de Git)
$root = Resolve-Path (Join-Path $PSScriptRoot "..")
$localLogo = Join-Path $root "branding\logo.png"
if (Test-Path $localLogo) {
    New-Item -ItemType Directory -Force -Path (Join-Path $OutputDir "branding") | Out-Null
    Copy-Item $localLogo (Join-Path $OutputDir "branding\logo.png") -Force
}

$localGuide = Join-Path $root "docs\GUIA_DE_USO.pdf"
if (Test-Path $localGuide) {
    New-Item -ItemType Directory -Force -Path (Join-Path $OutputDir "docs") | Out-Null
    Copy-Item $localGuide (Join-Path $OutputDir "docs\GUIA_DE_USO.pdf") -Force
}

Write-Host "Paquete portable generado en: $OutputDir" -ForegroundColor Cyan
