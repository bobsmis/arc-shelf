param(
    [string]$Configuration = "Release",
    [string]$PublishOutput = "dist\winui",
    [string]$InstallerName = "ArcShelf-Setup-win-x64"
)

$ErrorActionPreference = "Stop"

$root = Resolve-Path (Join-Path $PSScriptRoot "..")
$publishOutputPath = Join-Path $root $PublishOutput
$distPath = Join-Path $root "dist"
$installerOutputPath = Join-Path $distPath "installer"
$stagingPath = Join-Path $distPath "installer-staging"
$installerPath = Join-Path $installerOutputPath "$InstallerName.exe"
$sedPath = Join-Path $installerOutputPath "$InstallerName.sed"
$iexpress = Join-Path $env:SystemRoot "System32\iexpress.exe"

function Write-Utf8NoBomFile([string]$Path, [string]$Content) {
    [IO.File]::WriteAllText($Path, $Content, [Text.UTF8Encoding]::new($false))
}

function Write-DefaultEncodingFile([string]$Path, [string]$Content) {
    [IO.File]::WriteAllText($Path, $Content, [Text.Encoding]::Default)
}

Push-Location $root
try {
    if (-not (Test-Path $iexpress)) {
        throw "iexpress.exe was not found at $iexpress"
    }

    powershell -ExecutionPolicy Bypass -File scripts\publish-winui.ps1 `
        -Configuration $Configuration `
        -Output $PublishOutput

    if (Test-Path $stagingPath) {
        Remove-Item -LiteralPath $stagingPath -Recurse -Force
    }
    if (Test-Path $installerOutputPath) {
        Remove-Item -LiteralPath $installerOutputPath -Recurse -Force
    }

    New-Item -ItemType Directory -Path $stagingPath | Out-Null
    New-Item -ItemType Directory -Path $installerOutputPath | Out-Null
    Copy-Item -Path (Join-Path $publishOutputPath "*") -Destination $stagingPath -Recurse

    $installCmd = @'
@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1"
'@
    Write-Utf8NoBomFile (Join-Path $stagingPath "install.cmd") $installCmd

    $installPs1 = @'
$ErrorActionPreference = "Stop"

$appName = "Arc Shelf"
$appId = "ArcShelf"
$source = Split-Path -Parent $MyInvocation.MyCommand.Path
$installDir = Join-Path $env:LOCALAPPDATA "Programs\ArcShelf"
$exePath = Join-Path $installDir "ArcShelf.WinUI.exe"
$startMenuDir = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\Arc Shelf"
$desktopShortcut = Join-Path ([Environment]::GetFolderPath("DesktopDirectory")) "Arc Shelf.lnk"
$startMenuShortcut = Join-Path $startMenuDir "Arc Shelf.lnk"
$uninstallScript = Join-Path $installDir "Uninstall.ps1"

New-Item -ItemType Directory -Path $installDir -Force | Out-Null
Get-ChildItem -LiteralPath $source -Force |
    Where-Object { $_.Name -notin @("install.cmd", "install.ps1") } |
    Copy-Item -Destination $installDir -Recurse -Force

$uninstallContent = @"
`$ErrorActionPreference = "Stop"
`$installDir = "$($installDir.Replace("\", "\\"))"
`$startMenuDir = "$($startMenuDir.Replace("\", "\\"))"
`$desktopShortcut = "$($desktopShortcut.Replace("\", "\\"))"
`$uninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$appId"

Remove-Item -LiteralPath `$desktopShortcut -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath `$startMenuDir -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath `$uninstallKey -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath `$installDir -Recurse -Force -ErrorAction SilentlyContinue
"@
[IO.File]::WriteAllText($uninstallScript, $uninstallContent, [Text.UTF8Encoding]::new($false))

New-Item -ItemType Directory -Path $startMenuDir -Force | Out-Null
$shell = New-Object -ComObject WScript.Shell
foreach ($shortcutPath in @($desktopShortcut, $startMenuShortcut)) {
    $shortcut = $shell.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $exePath
    $shortcut.WorkingDirectory = $installDir
    $shortcut.IconLocation = "$exePath,0"
    $shortcut.Description = "Arc Shelf 本地第三方游戏管理库"
    $shortcut.Save()
}

$estimatedSize = [Math]::Ceiling(((Get-ChildItem -LiteralPath $installDir -Recurse -File | Measure-Object Length -Sum).Sum) / 1KB)
$uninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$appId"
New-Item -Path $uninstallKey -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name "DisplayName" -Value $appName -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name "DisplayVersion" -Value "0.1.0" -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name "Publisher" -Value "Arc Shelf" -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name "InstallLocation" -Value $installDir -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name "DisplayIcon" -Value $exePath -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name "UninstallString" -Value "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$uninstallScript`"" -PropertyType String -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name "NoModify" -Value 1 -PropertyType DWord -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name "NoRepair" -Value 1 -PropertyType DWord -Force | Out-Null
New-ItemProperty -Path $uninstallKey -Name "EstimatedSize" -Value $estimatedSize -PropertyType DWord -Force | Out-Null

Write-Host "Arc Shelf installed to $installDir"
'@
    Write-Utf8NoBomFile (Join-Path $stagingPath "install.ps1") $installPs1

    $files = Get-ChildItem -LiteralPath $stagingPath -File | Sort-Object Name
    $stringLines = New-Object System.Collections.Generic.List[string]
    $sourceFileLines = New-Object System.Collections.Generic.List[string]
    for ($i = 0; $i -lt $files.Count; $i += 1) {
        $key = "FILE$i"
        $stringLines.Add("$key=`"$($files[$i].Name)`"")
        $sourceFileLines.Add("%$key%=")
    }

    $sed = @"
[Version]
Class=IEXPRESS
SEDVersion=3

[Options]
PackagePurpose=InstallApp
ShowInstallProgramWindow=0
HideExtractAnimation=1
UseLongFileName=1
InsideCompressed=0
CAB_FixedSize=0
CAB_ResvCodeSigning=0
RebootMode=N
InstallPrompt=
DisplayLicense=
FinishMessage=Arc Shelf setup completed.
TargetName=$installerPath
FriendlyName=Arc Shelf Setup
AppLaunched=install.cmd
PostInstallCmd=<None>
AdminQuietInstCmd=install.cmd
UserQuietInstCmd=install.cmd
SourceFiles=SourceFiles

[Strings]
$($stringLines -join "`r`n")

[SourceFiles]
SourceFiles0=$stagingPath

[SourceFiles0]
$($sourceFileLines -join "`r`n")
"@
    Write-DefaultEncodingFile $sedPath $sed

    & $iexpress /N /Q $sedPath | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw "iexpress failed with exit code $LASTEXITCODE"
    }
    if (-not (Test-Path $installerPath)) {
        throw "Installer output was not created: $installerPath"
    }

    Write-Host "Arc Shelf EXE installer created at $installerPath"
}
finally {
    Pop-Location
}
