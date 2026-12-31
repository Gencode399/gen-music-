#Requires -Version 5.1
$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$tools = Join-Path $root 'tools'
New-Item -ItemType Directory -Force -Path $tools | Out-Null

# yt-dlp
$ytdlp = Join-Path $tools 'yt-dlp.exe'
if (-not (Test-Path $ytdlp)) {
    Write-Host 'yt-dlp indiriliyor…'
    Invoke-WebRequest -Uri 'https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe' -OutFile $ytdlp
}

# ffmpeg (gyan.dev essentials paketi)
$ffmpeg = Join-Path $tools 'ffmpeg.exe'
if (-not (Test-Path $ffmpeg)) {
    Write-Host 'ffmpeg indiriliyor…'
    $zip = Join-Path $tools 'ffmpeg.zip'
    Invoke-WebRequest -Uri 'https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip' -OutFile $zip
    $extractDir = Join-Path $tools 'ffmpeg-extract'
    Expand-Archive -Path $zip -DestinationPath $extractDir -Force
    $found = Get-ChildItem -Path $extractDir -Recurse -Filter 'ffmpeg.exe' | Select-Object -First 1
    if ($found) {
        Copy-Item $found.FullName $ffmpeg -Force
    }
    Remove-Item $zip -Force -ErrorAction SilentlyContinue
    Remove-Item $extractDir -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host 'Araçlar hazır:'
Get-ChildItem $tools -Filter '*.exe' | ForEach-Object {
    Write-Host "  $($_.Name)  ($([math]::Round($_.Length / 1MB, 1)) MB)"
}
