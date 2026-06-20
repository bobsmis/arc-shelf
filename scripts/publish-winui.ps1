param(
    [string]$Configuration = "Release",
    [string]$Output = "dist\winui"
)

$ErrorActionPreference = "Stop"

$root = Resolve-Path (Join-Path $PSScriptRoot "..")
$outputPath = Join-Path $root $Output

Push-Location $root
try {
    dotnet run --project tools\ArcShelf.Tools.Check\ArcShelf.Tools.Check.csproj --no-restore
    dotnet run --project tools\ArcShelf.Tools.SqliteCheck\ArcShelf.Tools.SqliteCheck.csproj --no-restore

    if (Test-Path $outputPath) {
        Remove-Item -LiteralPath $outputPath -Recurse -Force
    }

    dotnet publish src\ArcShelf.WinUI\ArcShelf.WinUI.csproj `
        --configuration $Configuration `
        --runtime win-x64 `
        --self-contained false `
        --output $outputPath

    $exe = Join-Path $outputPath "ArcShelf.WinUI.exe"
    if (-not (Test-Path $exe)) {
        throw "Publish did not produce ArcShelf.WinUI.exe"
    }

    Write-Host "Arc Shelf WinUI published to $outputPath"
}
finally {
    Pop-Location
}
