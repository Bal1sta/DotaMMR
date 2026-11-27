param([string]$Version = '1.0.0', [string]$ProjectRoot = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw 'Version must be X.Y.Z' }
$projectRoot = [IO.Path]::GetFullPath($ProjectRoot)
$publishDir = Join-Path $projectRoot "artifacts/publish/$Version/win-x64"
$releaseDir = Join-Path $projectRoot 'artifacts/releases'
New-Item -ItemType Directory -Force -Path $publishDir,$releaseDir | Out-Null
dotnet publish (Join-Path $projectRoot 'DotaMMR.csproj') -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:UseSharedCompilation=false "-p:Version=$Version" -o $publishDir
if ($LASTEXITCODE -ne 0) { throw 'Publish failed' }
$notes = Join-Path $projectRoot 'DISTRIBUTION.txt'
$notices = Join-Path $projectRoot 'THIRD_PARTY_NOTICES.md'
$zipPath = Join-Path $releaseDir "DotaMMR-$Version-win-x64.zip"
# Explicit allowlist: never include a developer's data, source tree, or local backup.
Compress-Archive -LiteralPath (Join-Path $publishDir 'DotaMMR.exe'),$notes,$notices -DestinationPath $zipPath -Force
$hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $zipPath).Hash.ToLowerInvariant()
"$hash  $([IO.Path]::GetFileName($zipPath))" | Set-Content -Encoding ascii -LiteralPath (Join-Path $releaseDir "DotaMMR-$Version-SHA256.txt")
Write-Output "Release package: $zipPath"
