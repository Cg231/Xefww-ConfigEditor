# Build the standalone single-file installer + app EXE for GitHub Release (tag: Apex).
# Requires: .NET 8 SDK on Windows. Internet needed once for NuGet runtime pack restore.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path $root 'release-out'
$publishDir = Join-Path $out 'publish'
$project = Join-Path $root 'XefwwConfigEditor\XefwwConfigEditor.csproj'

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Force -Path $publishDir | Out-Null

dotnet publish $project `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=none `
  -o $publishDir

if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

$finalExe = Join-Path $out 'XefwwConfigEditor.exe'
Copy-Item (Join-Path $publishDir 'XefwwConfigEditor.exe') $finalExe -Force
$size = (Get-Item $finalExe).Length

Write-Host ""
Write-Host "Built single-file EXE: $finalExe ($size bytes)" -ForegroundColor Green
Write-Host "This EXE runs alone (no DLLs needed) and acts as both the installer wizard and the app."
Write-Host "Upload it as the asset on GitHub Release tag 'Apex'."
