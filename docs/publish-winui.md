# Publishing Arc Shelf WinUI

## Publish command

Use the checked publish script:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\publish-winui.ps1
```

The script runs:

1. `ArcShelf.Tools.Check`
2. `ArcShelf.Tools.SqliteCheck`
3. `dotnet publish` for `src\ArcShelf.WinUI`

Output:

```text
dist\winui\ArcShelf.WinUI.exe
```

## ZIP package command

Use the checked package script:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\package-winui.ps1
```

The script runs the publish script, verifies required runtime files, creates a ZIP, then verifies the ZIP entries.

Output:

```text
dist\ArcShelf-WinUI-win-x64.zip
dist\ArcShelf-WinUI-win-x64.manifest.txt
```

## Unsigned MSIX command

Use the checked MSIX package script:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\package-msix.ps1
```

Output:

```text
dist\msix\ArcShelf-WinUI-win-x64.msix
```

This MSIX is unsigned. Windows requires a trusted certificate before installing an MSIX package. The script intentionally stops at package creation so release signing policy can be handled explicitly.

## Publish mode

Current mode:

- Runtime identifier: `win-x64`
- Configuration: `Release`
- Self-contained: `false`
- Single file: `false`

This is a framework-dependent publish. It keeps the output smaller and avoids embedding runtimes while the application is still under active development.

## Runtime data

The WinUI application stores user data outside the publish folder:

```text
%LocalAppData%\ArcShelf\arc-shelf.db
%LocalAppData%\ArcShelf\assets\
```

Backup and restore are handled inside the app through SQLite database copy/restore operations.

## Manual publish equivalent

```powershell
dotnet publish src\ArcShelf.WinUI\ArcShelf.WinUI.csproj `
  --configuration Release `
  --runtime win-x64 `
  --self-contained false `
  --output dist\winui
```

## Required packaged files

The package script validates these files:

- `ArcShelf.WinUI.exe`
- `ArcShelf.WinUI.dll`
- `ArcShelf.WinUI.runtimeconfig.json`
- `ArcShelf.Core.dll`
- `ArcShelf.Data.Sqlite.dll`
- `Microsoft.WindowsAppRuntime.Bootstrap.dll`
- `Microsoft.WinUI.dll`
- `e_sqlite3.dll`

## Signing note

The Windows SDK `signtool.exe` is available on the verified machine at:

```text
C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64\signtool.exe
```

Signing should use a real trusted release certificate. A self-signed certificate can be used for local testing, but users must trust that certificate before installing the MSIX.
