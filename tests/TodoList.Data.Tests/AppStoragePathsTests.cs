using TodoList.Data.Storage;

namespace TodoList.Data.Tests;

public sealed class AppStoragePathsTests
{
    [Fact]
    public void Constructor_derives_all_application_paths_from_root()
    {
        var root = CreateTemporaryRoot();

        var paths = new AppStoragePaths(root);

        Assert.Equal(root, paths.RootDirectory);
        Assert.Equal(Path.Combine(root, "todo.sqlite3"), paths.DatabasePath);
        Assert.Equal(Path.Combine(root, "Backups"), paths.BackupDirectory);
        Assert.Equal(Path.Combine(root, "Logs"), paths.LogDirectory);
        Assert.Equal(Path.Combine(root, "Logs", "crash.log"), paths.CrashLogPath);
    }

    [Fact]
    public void Constructor_rejects_blank_root_directory()
    {
        Assert.Throws<ArgumentException>(() => new AppStoragePaths(" "));
    }

    [Fact]
    public void EnsureCreated_creates_root_backup_and_log_directories()
    {
        var root = CreateTemporaryRoot();

        try
        {
            var paths = new AppStoragePaths(root);

            paths.EnsureCreated();

            Assert.True(Directory.Exists(paths.RootDirectory));
            Assert.True(Directory.Exists(paths.BackupDirectory));
            Assert.True(Directory.Exists(paths.LogDirectory));
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void EnsureCreated_moves_legacy_crash_log_when_destination_is_missing()
    {
        var root = CreateTemporaryRoot();

        try
        {
            Directory.CreateDirectory(root);
            var legacyPath = Path.Combine(root, "crash.log");
            File.WriteAllText(legacyPath, "legacy crash");
            var paths = new AppStoragePaths(root);

            paths.EnsureCreated();

            Assert.False(File.Exists(legacyPath));
            Assert.Equal("legacy crash", File.ReadAllText(paths.CrashLogPath));
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void EnsureCreated_does_not_overwrite_existing_crash_log()
    {
        var root = CreateTemporaryRoot();

        try
        {
            var paths = new AppStoragePaths(root);
            Directory.CreateDirectory(paths.LogDirectory);
            var legacyPath = Path.Combine(root, "crash.log");
            File.WriteAllText(legacyPath, "legacy crash");
            File.WriteAllText(paths.CrashLogPath, "current crash");

            paths.EnsureCreated();

            Assert.Equal("legacy crash", File.ReadAllText(legacyPath));
            Assert.Equal("current crash", File.ReadAllText(paths.CrashLogPath));
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    private static string CreateTemporaryRoot()
    {
        return Path.Combine(Path.GetTempPath(), "TodoList.Data.Tests", Guid.NewGuid().ToString("N"));
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
