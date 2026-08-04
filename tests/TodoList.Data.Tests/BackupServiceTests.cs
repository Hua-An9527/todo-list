using TodoList.Data.Backup;

namespace TodoList.Data.Tests;

public sealed class BackupServiceTests
{
    [Fact]
    public async Task Backup_copies_database_to_backup_directory()
    {
        var databasePath = TestDatabasePath.Create();
        await File.WriteAllTextAsync(databasePath, "database");
        var backupDirectory = Path.Combine(Path.GetTempPath(), "TodoList.Data.Tests", Guid.NewGuid().ToString("N"));
        var service = new BackupService();

        var backupPath = await service.BackupAsync(databasePath, backupDirectory, new DateTime(2026, 8, 2, 12, 0, 0));

        Assert.True(File.Exists(backupPath));
        Assert.Equal("database", await File.ReadAllTextAsync(backupPath));
        Assert.Contains("todo-backup-20260802-120000", Path.GetFileName(backupPath));
    }

    [Fact]
    public async Task Restore_first_backs_up_current_database_then_replaces_it()
    {
        var databasePath = TestDatabasePath.Create();
        await File.WriteAllTextAsync(databasePath, "current");
        var restorePath = TestDatabasePath.Create();
        await File.WriteAllTextAsync(restorePath, "restored");
        var backupDirectory = Path.Combine(Path.GetTempPath(), "TodoList.Data.Tests", Guid.NewGuid().ToString("N"));
        var service = new BackupService();

        var safetyBackupPath = await service.RestoreAsync(databasePath, restorePath, backupDirectory, new DateTime(2026, 8, 2, 12, 0, 0));

        Assert.Equal("current", await File.ReadAllTextAsync(safetyBackupPath));
        Assert.Equal("restored", await File.ReadAllTextAsync(databasePath));
    }
}
