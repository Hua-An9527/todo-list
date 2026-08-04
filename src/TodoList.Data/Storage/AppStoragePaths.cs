namespace TodoList.Data.Storage;

public sealed class AppStoragePaths
{
    public AppStoragePaths(string rootDirectory)
    {
        if (string.IsNullOrWhiteSpace(rootDirectory))
        {
            throw new ArgumentException("Application storage root cannot be blank.", nameof(rootDirectory));
        }

        RootDirectory = rootDirectory;
        DatabasePath = Path.Combine(rootDirectory, "todo.sqlite3");
        BackupDirectory = Path.Combine(rootDirectory, "Backups");
        LogDirectory = Path.Combine(rootDirectory, "Logs");
        CrashLogPath = Path.Combine(LogDirectory, "crash.log");
    }

    public string RootDirectory { get; }

    public string DatabasePath { get; }

    public string BackupDirectory { get; }

    public string LogDirectory { get; }

    public string CrashLogPath { get; }

    public static AppStoragePaths ForCurrentUser()
    {
        var rootDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TodoList");
        return new AppStoragePaths(rootDirectory);
    }

    public void EnsureCreated()
    {
        Directory.CreateDirectory(RootDirectory);
        Directory.CreateDirectory(BackupDirectory);
        Directory.CreateDirectory(LogDirectory);

        var legacyCrashLogPath = Path.Combine(RootDirectory, "crash.log");
        if (File.Exists(legacyCrashLogPath) && !File.Exists(CrashLogPath))
        {
            File.Move(legacyCrashLogPath, CrashLogPath);
        }
    }
}
