param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$OutputRoot = "${PSScriptRoot}\..\dist"
)

$repoRoot = Resolve-Path "$PSScriptRoot\.."
$publishDir = Join-Path $repoRoot "publish"

Write-Host "Publishing app..."
dotnet publish "$repoRoot\src\OfflineTranscriptor.App\OfflineTranscriptor.App.csproj" -c $Configuration -r $Runtime `
  /p:PublishSingleFile=true /p:SelfContained=true /p:IncludeNativeLibrariesForSelfExtract=true `
  -o $publishDir

$portableDir = Join-Path $OutputRoot "OfflineTranscriptorPortable"
if (Test-Path $portableDir) {
    Remove-Item $portableDir -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $portableDir | Out-Null

Copy-Item "$publishDir\OfflineTranscriptor.App.exe" "$portableDir\OfflineTranscriptor.exe"

$engineSource = Join-Path $repoRoot "assets\engine"
if (Test-Path $engineSource) {
    Copy-Item "$engineSource\*" $portableDir -Recurse -Force
}

Write-Host "Portable bundle ready at $portableDir"
