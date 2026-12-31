#Requires -Version 5.1
$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
Set-Location $root

# 1) Araçları indir (yt-dlp + ffmpeg)
& "$PSScriptRoot\download-tools.ps1"

$project = 'src\GenMusic.App\GenMusic.App.csproj'
$publishDir = Join-Path $root 'publish'

# 2) Restore + Publish (tek dosya .exe)
Write-Host 'Restore…'
dotnet restore $project -r win-x64

Write-Host 'Publish (tek dosya .exe)…'
dotnet publish $project -c Release -r win-x64 --self-contained true -o $publishDir /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true

# 3) Araçları exe yanına kopyala
$tools = Join-Path $root 'tools'
$destTools = Join-Path $publishDir 'tools'
New-Item -ItemType Directory -Force -Path $destTools | Out-Null
Copy-Item (Join-Path $tools 'yt-dlp.exe') $destTools -Force -ErrorAction SilentlyContinue
Copy-Item (Join-Path $tools 'ffmpeg.exe') $destTools -Force -ErrorAction SilentlyContinue

Write-Host ''
Write-Host "Tamam! Uygulama: $publishDir\GenMusic.exe"
