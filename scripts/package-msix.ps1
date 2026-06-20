param(
    [string]$Configuration = "Release",
    [string]$PublishOutput = "dist\winui",
    [string]$PackageName = "ArcShelf-WinUI-win-x64"
)

$ErrorActionPreference = "Stop"

$root = Resolve-Path (Join-Path $PSScriptRoot "..")
$publishOutputPath = Join-Path $root $PublishOutput
$distPath = Join-Path $root "dist"
$msixOutputPath = Join-Path $distPath "msix"
$stagingPath = Join-Path $distPath "msix-staging"
$manifestTemplate = Join-Path $root "packaging\msix\AppxManifest.xml"
$msixPath = Join-Path $msixOutputPath "$PackageName.msix"
$makeAppx = "C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64\makeappx.exe"

function New-PlaceholderPng([string]$Path) {
    $bytes = [Convert]::FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==")
    [IO.File]::WriteAllBytes($Path, $bytes)
}

Push-Location $root
try {
    if (-not (Test-Path $makeAppx)) {
        throw "makeappx.exe was not found at $makeAppx"
    }
    if (-not (Test-Path $manifestTemplate)) {
        throw "MSIX manifest template was not found at $manifestTemplate"
    }

    powershell -ExecutionPolicy Bypass -File scripts\publish-winui.ps1 `
        -Configuration $Configuration `
        -Output $PublishOutput

    if (Test-Path $stagingPath) {
        Remove-Item -LiteralPath $stagingPath -Recurse -Force
    }
    if (Test-Path $msixOutputPath) {
        Remove-Item -LiteralPath $msixOutputPath -Recurse -Force
    }

    New-Item -ItemType Directory -Path $stagingPath | Out-Null
    New-Item -ItemType Directory -Path $msixOutputPath | Out-Null
    Copy-Item -Path (Join-Path $publishOutputPath "*") -Destination $stagingPath -Recurse
    Copy-Item -LiteralPath $manifestTemplate -Destination (Join-Path $stagingPath "AppxManifest.xml")

    $assetsPath = Join-Path $stagingPath "Assets"
    New-Item -ItemType Directory -Path $assetsPath | Out-Null
    New-PlaceholderPng (Join-Path $assetsPath "StoreLogo.png")
    New-PlaceholderPng (Join-Path $assetsPath "Square150x150Logo.png")
    New-PlaceholderPng (Join-Path $assetsPath "Square44x44Logo.png")
    New-PlaceholderPng (Join-Path $assetsPath "Wide310x150Logo.png")

    & $makeAppx pack /d $stagingPath /p $msixPath /o | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw "makeappx failed with exit code $LASTEXITCODE"
    }
    if (-not (Test-Path $msixPath)) {
        throw "MSIX output was not created: $msixPath"
    }

    Write-Host "Arc Shelf unsigned MSIX created at $msixPath"
}
finally {
    Pop-Location
}
