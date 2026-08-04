namespace TodoList.Data.Tests;

internal static class TestDatabasePath
{
    public static string Create()
    {
        var directory = Path.Combine(Path.GetTempPath(), "TodoList.Data.Tests");
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, $"{Guid.NewGuid():N}.sqlite3");
    }
}
