namespace TodoList.Data.Backup;

public sealed class BackupService
{
    public async Task<string> BackupAsync(string databasePath, string backupDirectory, DateTime timestamp)
    {
        if (!File.Exists(databasePath))
        {
            throw new FileNotFoundException("Database file does not exist.", databasePath);
        }

        Directory.CreateDirectory(backupDirectory);
        var backupPath = Path.Combine(backupDirectory, $"todo-backup-{timestamp:yyyyMMdd-HHmmss}.sqlite3");
        await using var source = File.Open(databasePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        await using var target = File.Open(backupPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await source.CopyToAsync(target);
        return backupPath;
    }

    public async Task<string> RestoreAsync(string databasePath, string restoreFromPath, string backupDirectory, DateTime timestamp)
    {
        if (!File.Exists(restoreFromPath))
        {
            throw new FileNotFoundException("Restore source does not exist.", restoreFromPath);
        }

        var safetyBackupPath = await BackupAsync(databasePath, backupDirectory, timestamp);
        await using var source = File.Open(restoreFromPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        await using var target = File.Open(databasePath, FileMode.Create, FileAccess.Write, FileShare.None);
        await source.CopyToAsync(target);
        return safetyBackupPath;
    }
}
