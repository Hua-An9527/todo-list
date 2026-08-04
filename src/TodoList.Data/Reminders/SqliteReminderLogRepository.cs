using Microsoft.Data.Sqlite;
using TodoList.Data.Database;

namespace TodoList.Data.Reminders;

public sealed class SqliteReminderLogRepository
{
    private readonly DatabaseOptions _options;

    public SqliteReminderLogRepository(DatabaseOptions options)
    {
        _options = options;
    }

    public async Task<IReadOnlySet<Guid>> GetLoggedTaskIdsAsync()
    {
        await using var connection = new SqliteConnection(_options.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "select task_id from reminder_logs;";
        await using var reader = await command.ExecuteReaderAsync();
        var ids = new HashSet<Guid>();
        while (await reader.ReadAsync())
        {
            ids.Add(Guid.Parse(reader.GetString(0)));
        }

        return ids;
    }

    public async Task<bool> HasReminderLogAsync(Guid taskId)
    {
        await using var connection = new SqliteConnection(_options.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "select 1 from reminder_logs where task_id = $task_id limit 1;";
        command.Parameters.AddWithValue("$task_id", taskId.ToString());
        var result = await command.ExecuteScalarAsync();
        return result is not null;
    }

    public async Task SaveReminderLogAsync(Guid taskId, DateTime remindedAt)
    {
        await using var connection = new SqliteConnection(_options.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            insert into reminder_logs (task_id, reminded_at)
            values ($task_id, $reminded_at)
            on conflict(task_id) do update set
                reminded_at = excluded.reminded_at;
            """;
        command.Parameters.AddWithValue("$task_id", taskId.ToString());
        command.Parameters.AddWithValue("$reminded_at", remindedAt.ToString("O"));
        await command.ExecuteNonQueryAsync();
    }
}
