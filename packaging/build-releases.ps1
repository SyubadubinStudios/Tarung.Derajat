param(
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$AppProj = Join-Path $RepoRoot "src\TarungDerajat.App\TarungDerajat.App.csproj"
$ReleaseDir = Join-Path $RepoRoot "release"
$StagingRoot = Join-Path $ReleaseDir "_staging"

Write-Host "================================================================="
Write-Host "  TARUNG DERAJAT: LEGENDA JAGOAN NUSANTARA — RELEASE BUILDER v$Version"
Write-Host "  Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios"
Write-Host "================================================================="

New-Item -ItemType Directory -Force -Path $ReleaseDir, $StagingRoot | Out-Null

# Helper: Publish self-contained .NET 10 release build for a target RID
function Publish-Target([string]$Rid) {
    $out = Join-Path $StagingRoot $Rid
    if (Test-Path $out) { Remove-Item -Recurse -Force $out }
    Write-Host ">>> Publishing self-contained $Rid ..."
    dotnet publish $AppProj -c Release -r $Rid --self-contained true -p:DebugType=None -p:DebugSymbols=false -o $out | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for $Rid" }
    return $out
}

# 1. WINDOWS (win-x64) -> WiX v5 MSI Installer + Portable ZIP
$winPub = Publish-Target "win-x64"

$msiOut = Join-Path $ReleaseDir "TarungDerajat-$Version-win-x64-Setup.msi"
Write-Host ">>> Building Windows MSI Installer via WiX v5 ..."
wix build (Join-Path $PSScriptRoot "windows\TarungDerajat.wxs") -arch x64 -d "PublishDir=$winPub" -o $msiOut
if ($LASTEXITCODE -ne 0) { throw "WiX MSI build failed" }

$winZip = Join-Path $ReleaseDir "TarungDerajat-$Version-win-x64-portable.zip"
if (Test-Path $winZip) { Remove-Item $winZip -Force }
Write-Host ">>> Creating Windows Portable ZIP ..."
Compress-Archive -Path "$winPub\*" -DestinationPath $winZip -CompressionLevel Optimal

# 2. LINUX (linux-x64) -> Debian/Ubuntu .deb Installer + Universal .tar.gz with install.sh
$linuxPub = Publish-Target "linux-x64"

$debOut = Join-Path $ReleaseDir "tarung-derajat_${Version}_amd64.deb"
Write-Host ">>> Building Debian/Ubuntu .deb Installer ..."
python (Join-Path $PSScriptRoot "linux\make_deb.py") $linuxPub $debOut $Version
if ($LASTEXITCODE -ne 0) { throw "Linux .deb build failed" }

$linuxTar = Join-Path $ReleaseDir "TarungDerajat-$Version-linux-x64.tar.gz"
Write-Host ">>> Building Linux Universal Tarball Installer ..."
python (Join-Path $PSScriptRoot "linux\make_linux_tarball.py") $linuxPub $linuxTar $Version
if ($LASTEXITCODE -ne 0) { throw "Linux tarball build failed" }

# 3. MACOS APPLE SILICON (osx-arm64) -> Tarung Derajat.app Bundle + install-macos.command
$macArmPub = Publish-Target "osx-arm64"
$macArmTar = Join-Path $ReleaseDir "TarungDerajat-$Version-macos-arm64.tar.gz"
Write-Host ">>> Building macOS Apple Silicon (arm64) .app Installer Bundle ..."
python (Join-Path $PSScriptRoot "macos\make_macos_bundle.py") $macArmPub $macArmTar "arm64" $Version
if ($LASTEXITCODE -ne 0) { throw "macOS arm64 bundle build failed" }

# 4. MACOS INTEL (osx-x64) -> Tarung Derajat.app Bundle + install-macos.command
$macX64Pub = Publish-Target "osx-x64"
$macX64Tar = Join-Path $ReleaseDir "TarungDerajat-$Version-macos-x64.tar.gz"
Write-Host ">>> Building macOS Intel (x64) .app Installer Bundle ..."
python (Join-Path $PSScriptRoot "macos\make_macos_bundle.py") $macX64Pub $macX64Tar "x64" $Version
if ($LASTEXITCODE -ne 0) { throw "macOS x64 bundle build failed" }

# Clean temporary staging directory so release/ stays ultra-clean
Remove-Item -Recurse -Force $StagingRoot

# Generate SHA256SUMS.txt
$sumFile = Join-Path $ReleaseDir "SHA256SUMS.txt"
$artifacts = Get-ChildItem $ReleaseDir -File | Where-Object { $_.Extension -in ".msi", ".zip", ".deb", ".gz" } | Sort-Object Name
$lines = foreach ($a in $artifacts) {
    $hash = (Get-FileHash $a.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $($a.Name)"
}
$lines | Set-Content -Path $sumFile -Encoding UTF8

Write-Host ""
Write-Host "=== RELEASE INSTALLERS READY ==="
$artifacts | Select-Object Name, @{Name="SizeMB"; Expression={[math]::Round($_.Length / 1MB, 2)}} | Format-Table -AutoSize
