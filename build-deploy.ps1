# RS-PixelTexture Build and Deploy Script
param(
    [string]$Configuration = "Debug",
    [string]$GameDir = "E:\game\EFT 4.0 fika\EFT 4.0"
)

$ErrorActionPreference = "Stop"
$ProjectDir = $PSScriptRoot

Write-Host "========================================" -ForegroundColor Cyan
Write-Host " RS-PixelTexture Build & Deploy Tool" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# 1. Build
Write-Host "[1/3] Building projects..." -ForegroundColor Yellow
$slnPath = Join-Path $ProjectDir "RS-PixelTexture.slnx"
dotnet build $slnPath -c $Configuration
if ($LASTEXITCODE -ne 0) {
    Write-Host "Build failed!" -ForegroundColor Red
    exit 1
}
Write-Host "Build succeeded!" -ForegroundColor Green
Write-Host ""

# 2. Output paths
$ServerDir = Join-Path $ProjectDir "Server"
$ClientDir = Join-Path $ProjectDir "Client"
$ServerOutput = Join-Path $ServerDir "bin\$Configuration\net9.0"
$ClientOutput = Join-Path $ClientDir "bin\$Configuration\netstandard2.1"

$ServerDest = Join-Path $GameDir "SPT\user\mods\RS-PixelTexture"
$ClientDest = Join-Path $GameDir "BepInEx\plugins\RS-PixelTexture"

# 3. Deploy Server
Write-Host "[2/3] Deploying server mod..." -ForegroundColor Yellow
if (!(Test-Path $ServerDest)) {
    New-Item -ItemType Directory -Path $ServerDest -Force | Out-Null
}

# Copy package.json (SPT reads metadata from this file)
$pkgJson = Join-Path $ServerDir "package.json"
if (Test-Path $pkgJson) { Copy-Item $pkgJson $ServerDest -Force }

# Copy only the main mod DLL (Shared code embedded)
Copy-Item (Join-Path $ServerOutput "RS-PixelTexture.Server.dll") $ServerDest -Force

# Copy Newtonsoft.Json dependency (not in SPT probing path)
$gameNewtonsoft = Join-Path $GameDir "Newtonsoft.Json.dll"
if (Test-Path $gameNewtonsoft) {
    Copy-Item $gameNewtonsoft $ServerDest -Force
}

# Copy wwwroot
$wwwrootSrc = Join-Path $ServerDir "wwwroot"
$wwwrootDest = Join-Path $ServerDest "wwwroot"
if (Test-Path $wwwrootDest) {
    Remove-Item $wwwrootDest -Recurse -Force
}
Copy-Item $wwwrootSrc $wwwrootDest -Recurse

Write-Host "Server deployed to: $ServerDest" -ForegroundColor Green
Write-Host ""

# 4. Deploy Client
Write-Host "[3/3] Deploying client mod..." -ForegroundColor Yellow
if (!(Test-Path $ClientDest)) {
    New-Item -ItemType Directory -Path $ClientDest -Force | Out-Null
}

# Copy DLLs
Get-ChildItem $ClientOutput -Filter "*.dll" | ForEach-Object {
    Copy-Item $_.FullName $ClientDest -Force
}

Write-Host "Client deployed to: $ClientDest" -ForegroundColor Green
Write-Host ""

Write-Host "========================================" -ForegroundColor Cyan
Write-Host " Deployment complete!" -ForegroundColor Green
Write-Host ""
Write-Host " Server: $ServerDest" -ForegroundColor White
Write-Host " Client: $ClientDest" -ForegroundColor White
Write-Host ""
Write-Host " Configuration:" -ForegroundColor Yellow
Write-Host "   Press F12 in-game -> RS-PixelTexture to adjust settings" -ForegroundColor Yellow
Write-Host "   Server web panel: http://localhost:6969/pixel-texture/" -ForegroundColor Yellow
Write-Host "========================================" -ForegroundColor Cyan
