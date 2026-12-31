# Build single-file exe for GitHub Release
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path $root 'release-out'
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Force -Path $out | Out-Null

dotnet publish (Join-Path $root 'XefwwConfigEditor\XefwwConfigEditor.csproj') -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o (Join-Path $out 'publish')
Copy-Item (Join-Path $out 'publish\XefwwConfigEditor.exe') (Join-Path $out 'XefwwConfigEditor.exe') -Force
Write-Host "Built: $out\XefwwConfigEditor.exe" -ForegroundColor Green
