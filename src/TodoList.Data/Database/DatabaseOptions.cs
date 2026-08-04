namespace TodoList.Data.Database;

public sealed record DatabaseOptions(string DatabasePath)
{
    public string ConnectionString => $"Data Source={DatabasePath}";
}
