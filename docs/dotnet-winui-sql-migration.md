# Arc Shelf .NET / WinUI / SQL Migration

## Target stack

- Language: C#
- Runtime: .NET 10
- Desktop UI: WinUI 3 through Windows App SDK
- Local SQL database: SQLite through `Microsoft.Data.Sqlite`

SQLite is the pragmatic SQL choice for this application because Arc Shelf is a single-user local desktop library manager. It avoids a SQL Server service dependency while still providing relational tables, indexes, transactions, and durable local storage.

## Project layout

- `src/ArcShelf.Core`
  - Buildable domain layer.
  - Contains game models, artwork metadata, launch log models, repository interfaces, seed data, and services.
- `src/ArcShelf.Data.Sqlite`
  - SQL persistence layer.
  - Creates `Games` and `LaunchLog` tables.
  - Uses WAL mode and indexes for stable local desktop storage.
- `src/ArcShelf.WinUI`
  - WinUI 3 shell scaffold.
  - Mirrors the Figma-inspired layout: navigation, game grid, and inspector.
  - Loads games from SQLite through `GameLibraryService`.
  - Calls `LaunchService` and writes launch attempts to SQLite.
  - Supports add, edit, save, and delete against SQLite.
  - Uses WinUI file/folder pickers for executable, working directory, source folder, and scan folder selection.
  - Imports scanned launch targets into SQLite.
  - Supports SQLite database backup and restore.
  - Imports cover, banner, and icon assets into `%LocalAppData%\ArcShelf\assets`.
  - Renders imported cover assets on game cards.
  - Uses cover-aware game cards with status badges and metadata.
  - Uses a scrollable grouped inspector for details, paths, artwork, and actions.
- `tools/ArcShelf.Tools.Check`
  - Buildable validation tool for the C# core.
- `tools/ArcShelf.Tools.SqliteCheck`
  - Buildable validation tool for SQLite schema, seed import, CRUD, artwork import, folder scanning, scanned-game import, backup/restore, and launch log persistence.

## Current environment status

Verified locally:

```powershell
dotnet run --project tools\ArcShelf.Tools.Check\ArcShelf.Tools.Check.csproj
dotnet run --project tools\ArcShelf.Tools.SqliteCheck\ArcShelf.Tools.SqliteCheck.csproj
dotnet build src\ArcShelf.Core\ArcShelf.Core.csproj --no-restore
dotnet build tools\ArcShelf.Tools.Check\ArcShelf.Tools.Check.csproj --no-restore
```

Current machine state:

- .NET 10 SDK is installed.
- WinUI templates are not installed, so the WinUI project was scaffolded manually.
- `Microsoft.WindowsAppSDK` restores successfully.
- `Microsoft.Data.Sqlite` restores successfully.
- `SQLitePCLRaw.bundle_e_sqlite3` is pinned to `3.0.0` so the resolved native SQLite package is `SQLitePCLRaw.lib.e_sqlite3 3.50.3`, avoiding the previous high-severity warning from `2.1.11`.

## Required before full WinUI build

Build:

```powershell
dotnet restore ArcShelf.slnx
dotnet build ArcShelf.slnx
```

Verified result: `dotnet build ArcShelf.slnx --no-restore` completes with 0 warnings and 0 errors.

## Migration direction

1. Keep `ArcShelf.Core` as the stable center of the application.
2. Add MSIX installer metadata and signing workflow if distribution requires installable packages.
3. Keep the public repository focused on the WinUI desktop application.

## Publish

The WinUI publish and ZIP package workflow is documented in `docs/publish-winui.md`.

Verified package output:

```text
dist\ArcShelf-WinUI-win-x64.zip
dist\ArcShelf-WinUI-win-x64.manifest.txt
```
