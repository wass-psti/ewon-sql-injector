# Apply Database Discovery Patch

Apply this patch ONLY to the feature worktree:

```text
C:\Users\lucke\source\repos\EwonParserTest-DatabaseDiscovery
```

Do not copy these files to the stable `EwonParserTest` worktree.

## Files to replace

- `MainForm.cs`
- `Database\PostgresImporter.cs`

## New files/folders

- `Models\DatabaseOption.cs`
- `Configuration\DatabaseSettings.cs`
- `Services\DatabaseSettingsService.cs`
- `Dialogs\AddDatabaseDialog.cs`

The existing parser, `DatabasePreviewRow`, `EwonRecord`, project file, and
injection behavior remain unchanged.

## Build

```powershell
cd C:\Users\lucke\source\repos\EwonParserTest-DatabaseDiscovery

Remove-Item .\bin -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item .\obj -Recurse -Force -ErrorAction SilentlyContinue

dotnet restore
dotnet build
dotnet run
```

## Expected workflow

1. Enter PostgreSQL Host, Port, Username and Password.
2. Click **Detect / Refresh Databases**.
3. Select a detected database.
4. Compatible historian tables are loaded automatically.
5. A database may also be added manually with **Add**.
6. **Remove / Hide** only removes/hides the database name from this application's
   dropdown. It never executes `DROP DATABASE`.
7. Select the Ewon TXT export, parse it, and inject as before.

## Local settings

Saved/hidden database names are stored in:

```text
%LocalAppData%\EwonSqlInjector\database-settings.json
```

The PostgreSQL password is NOT written to this JSON file.

## Detection scope

This feature discovers databases on the PostgreSQL server identified by the
operator's Host and Port. It does not scan the entire LAN for PostgreSQL servers.
