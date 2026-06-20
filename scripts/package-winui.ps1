param(
    [string]$Configuration = "Release",
    [string]$PublishOutput = "dist\winui",
    [string]$PackageName = "ArcShelf-WinUI-win-x64"
)

$ErrorActionPreference = "Stop"

$root = Resolve-Path (Join-Path $PSScriptRoot "..")
$publishOutputPath = Join-Path $root $PublishOutput
$distPath = Join-Path $root "dist"
$zipPath = Join-Path $distPath "$PackageName.zip"
$manifestPath = Join-Path $distPath "$PackageName.manifest.txt"

Push-Location $root
try {
    Add-Type -AssemblyName System.IO.Compression.FileSystem

    powershell -ExecutionPolicy Bypass -File scripts\publish-winui.ps1 `
        -Configuration $Configuration `
        -Output $PublishOutput

    if (Test-Path $zipPath) {
        Remove-Item -LiteralPath $zipPath -Force
    }
    if (Test-Path $manifestPath) {
        Remove-Item -LiteralPath $manifestPath -Force
    }

    $requiredFiles = @(
        "ArcShelf.WinUI.exe",
        "ArcShelf.WinUI.dll",
        "ArcShelf.WinUI.runtimeconfig.json",
        "ArcShelf.Core.dll",
        "ArcShelf.Data.Sqlite.dll",
        "Microsoft.WindowsAppRuntime.Bootstrap.dll",
        "Microsoft.WinUI.dll",
        "e_sqlite3.dll"
    )

    foreach ($file in $requiredFiles) {
        $path = Join-Path $publishOutputPath $file
        if (-not (Test-Path $path)) {
            throw "Published output is missing required file: $file"
        }
    }

    Compress-Archive -Path (Join-Path $publishOutputPath "*") -DestinationPath $zipPath -CompressionLevel Optimal

    $zipEntries = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
    try {
        foreach ($file in $requiredFiles) {
            if (-not ($zipEntries.Entries | Where-Object { $_.FullName -eq $file })) {
                throw "Package is missing required entry: $file"
            }
        }
    }
    finally {
        $zipEntries.Dispose()
    }

    $files = Get-ChildItem -Path $publishOutputPath -File | Sort-Object Name
    $totalBytes = ($files | Measure-Object -Property Length -Sum).Sum
    $lines = @(
        "Arc Shelf WinUI package",
        "Package: $zipPath",
        "Created: $(Get-Date -Format o)",
        "Configuration: $Configuration",
        "Runtime: win-x64",
        "SelfContained: false",
        "Files: $($files.Count)",
        "TotalBytes: $totalBytes",
        "",
        "Required files:"
    )
    $lines += $requiredFiles | ForEach-Object { "- $_" }
    $lines += ""
    $lines += "Published files:"
    $lines += $files | ForEach-Object { "- $($_.Name) $($_.Length)" }
    Set-Content -LiteralPath $manifestPath -Value $lines -Encoding UTF8

    Write-Host "Arc Shelf WinUI packaged to $zipPath"
    Write-Host "Manifest written to $manifestPath"
}
finally {
    Pop-Location
}
