# Application Storage Directories Design

## Goal

Standardize all application-owned local files under one per-user directory:

```text
%LOCALAPPDATA%\TodoList\
|-- todo.sqlite3
|-- Backups\
`-- Logs\
```

The existing database path remains unchanged so current user data does not need to move.

## Path Ownership

Add one application-level path provider that exposes:

- `RootDirectory`: `%LOCALAPPDATA%\TodoList`
- `DatabasePath`: `%LOCALAPPDATA%\TodoList\todo.sqlite3`
- `BackupDirectory`: `%LOCALAPPDATA%\TodoList\Backups`
- `LogDirectory`: `%LOCALAPPDATA%\TodoList\Logs`
- `CrashLogPath`: `%LOCALAPPDATA%\TodoList\Logs\crash.log`

Application code must consume these properties instead of rebuilding paths independently.

## Startup Behavior

Before database initialization, create the root, backup, and log directories. SQLite continues to create `todo.sqlite3` when the database connection is opened for the first time.

If `%LOCALAPPDATA%\TodoList\crash.log` exists and `Logs\crash.log` does not, move the old file into `Logs`. If both files already exist, leave the old file untouched to avoid overwriting diagnostic data.

Directory creation or legacy-log migration failure must flow through the existing startup exception handling. Crash logging itself remains best effort: it creates the log directory before writing.

## Integration

- `AppData.InitializeAsync` initializes the directory layout and constructs `DatabaseOptions` from the centralized database path.
- `App.WriteCrashLog` writes to the centralized crash-log path.
- `BackupService` keeps accepting an explicit backup directory; application callers can use the centralized backup directory without coupling the Data project to Windows application folders.
- Settings continues to display the resolved database path.

## Verification

Add focused tests for path construction, directory creation, and safe legacy crash-log migration by allowing the path provider to operate on a supplied root directory in tests. Run only the new focused tests and the WinUI x64 build; do not run the full regression suite.
