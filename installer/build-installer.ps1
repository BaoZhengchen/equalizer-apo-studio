#requires -Version 7.2
<#
.SYNOPSIS
  Builds the single-file Equalizer APO Studio installer.
.DESCRIPTION
  1. Publishes the WinUI frontend self-contained (.NET 10 + Windows App SDK 1.8).
  2. Copies the modified ASH Toolset engine into the payload.
  3. Compiles installer\EqualizerAPOStudio.iss with Inno Setup 7 (ISCC).
  The official Equalizer APO 1.4.2 installer + source archive are taken from
  installer\vendor\equalizer-apo (unmodified; GPL-2.0).
#>
param(
    [string]$AshDist = "",
    [string]$Iscc = "C:\Program Files\Inno Setup 7\ISCC.exe",
    [switch]$SkipPublish
)

$ErrorActionPreference = "Stop"
$installerDir = $PSScriptRoot
$repo = Split-Path -Parent $installerDir
$project = Join-Path $repo "apo-studio\ApoStudio.csproj"
$payload = Join-Path $installerDir "payload"
$frontOut = Join-Path $payload "apo-studio"
$engineOut = Join-Path $payload "ash_toolset_zh"

if (-not $AshDist) { $AshDist = Join-Path $repo "ash-toolset-zh\dist\ash_toolset_zh" }
if (-not (Test-Path -LiteralPath (Join-Path $AshDist "ash_toolset_zh.exe"))) {
    throw "ASH engine distribution not found at '$AshDist'. Build ash-toolset-zh first (packaging\build.ps1) or pass -AshDist <path>."
}
if (-not (Test-Path -LiteralPath $Iscc)) {
    throw "Inno Setup 7 compiler not found at '$Iscc'. Install Inno Setup 7 from https://jrsoftware.org/isdl.php or pass -Iscc <path>."
}
foreach ($required in @(
    "vendor\equalizer-apo\EqualizerAPO-x64-1.4.2.exe",
    "vendor\equalizer-apo\EqualizerAPO-src-1.4.2.zip",
    "vendor\equalizer-apo\License.txt",
    "EqualizerAPOStudio.iss")) {
    if (-not (Test-Path -LiteralPath (Join-Path $installerDir $required))) {
        throw "Missing installer input: $required"
    }
}

New-Item -ItemType Directory -Path $payload -Force | Out-Null

if (-not $SkipPublish) {
    if (Test-Path -LiteralPath $frontOut) { Remove-Item -LiteralPath $frontOut -Recurse -Force }
    Write-Host "Publishing self-contained WinUI frontend..."
    dotnet publish $project -c Release -p:Platform=x64 -r win-x64 --self-contained true -p:WindowsAppSDKSelfContained=true -o $frontOut
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($LASTEXITCODE)" }
}
if (-not (Test-Path -LiteralPath (Join-Path $frontOut "ApoStudio.exe"))) { throw "Self-contained frontend missing from payload." }

Write-Host "Copying ASH Toolset 简体中文 engine..."
New-Item -ItemType Directory -Path $engineOut -Force | Out-Null
& robocopy $AshDist $engineOut /MIR /COPY:DAT /R:1 /W:1 /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw "robocopy of ASH engine failed ($LASTEXITCODE)" }
if (-not (Test-Path -LiteralPath (Join-Path $engineOut "ash_toolset_zh.exe"))) { throw "ASH engine missing from payload." }

$outputDir = Join-Path $installerDir "output"
New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
Write-Host "Compiling EqualizerAPOStudio-Setup-0.2.0.exe with Inno Setup..."
Push-Location $installerDir
try {
    & $Iscc (Join-Path $installerDir "EqualizerAPOStudio.iss") | Tee-Object -FilePath (Join-Path $outputDir "iscc.log") | Select-Object -Last 25
    $isccExit = $LASTEXITCODE
} finally {
    Pop-Location
}
if ($isccExit -ne 0) { throw "ISCC failed ($isccExit)" }
$setup = Join-Path $outputDir "EqualizerAPOStudio-Setup-0.2.0.exe"
if (-not (Test-Path -LiteralPath $setup)) { throw "Setup.exe was not produced." }
$hash = (Get-FileHash -LiteralPath $setup -Algorithm SHA256).Hash.ToLowerInvariant()
$size = (Get-Item -LiteralPath $setup).Length
"setup=$setup"
"size_bytes=$size"
"sha256=$hash"
"$hash  EqualizerAPOStudio-Setup-0.2.0.exe" | Set-Content -LiteralPath (Join-Path $outputDir 'SHA256SUMS.txt') -Encoding ascii
