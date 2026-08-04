using Microsoft.Data.Sqlite;
using TodoList.Core.Tasks;
using TodoList.Data.Database;

namespace TodoList.Data.Tasks;

public sealed class SqliteTaskRepository
{
    private readonly DatabaseOptions _options;

    public SqliteTaskRepository(DatabaseOptions options)
    {
        _options = options;
    }

    public async Task SaveAsync(TodoTask task)
    {
        await using var connection = new SqliteConnection(_options.ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await UpsertTask(connection, task);
        await ReplaceTags(connection, task);
        await ReplaceSubtasks(connection, task);

        await transaction.CommitAsync();
    }

    public async Task<IReadOnlyList<TodoTask>> GetAllAsync()
    {
        await using var connection = new SqliteConnection(_options.ConnectionString);
        await connection.OpenAsync();

        var tags = await ReadTags(connection);
        var subtasks = await ReadSubtasks(connection);
        var tasks = new List<TodoTask>();

        await using var command = connection.CreateCommand();
        command.CommandText = "select * from tasks order by due_at, title;";
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var id = Guid.Parse(reader.GetString(reader.GetOrdinal("id")));
            tasks.Add(new TodoTask(
                id,
                Guid.Parse(reader.GetString(reader.GetOrdinal("series_id"))),
                reader.GetString(reader.GetOrdinal("title")),
                reader.GetString(reader.GetOrdinal("description")),
                Enum.Parse<TaskPriority>(reader.GetString(reader.GetOrdinal("priority"))),
                ReadNullableGuid(reader, "category_id"),
                tags.GetValueOrDefault(id, []),
                Enum.Parse<TodoTaskType>(reader.GetString(reader.GetOrdinal("type"))),
                Enum.Parse<TodoTaskStatus>(reader.GetString(reader.GetOrdinal("status"))),
                ReadNullableEnum<TodoTaskStatus>(reader, "status_before_trash"),
                ReadDateTime(reader, "start_at"),
                ReadDateTime(reader, "due_at"),
                ReadNullableDateTime(reader, "reminder_at"),
                reader.GetDouble(reader.GetOrdinal("estimated_hours")),
                subtasks.GetValueOrDefault(id, []),
                ReadDateTime(reader, "created_at"),
                ReadDateTime(reader, "updated_at"),
                ReadNullableDateTime(reader, "completed_at"),
                ReadNullableDateTime(reader, "deleted_at")));
        }

        return tasks;
    }

    public async Task MoveToTrashAsync(Guid taskId, DateTime deletedAt)
    {
        var existing = (await GetAllAsync()).Single(task => task.Id == taskId);
        await SaveAsync(existing.MoveToTrash(deletedAt));
    }

    private static async Task UpsertTask(SqliteConnection connection, TodoTask task)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            insert into tasks (
                id, series_id, title, description, priority, category_id,
                type, status, status_before_trash, start_at, due_at, reminder_at,
                estimated_hours, created_at, updated_at, completed_at, deleted_at
            ) values (
                $id, $series_id, $title, $description, $priority, $category_id,
                $type, $status, $status_before_trash, $start_at, $due_at, $reminder_at,
                $estimated_hours, $created_at, $updated_at, $completed_at, $deleted_at
            )
            on conflict(id) do update set
                series_id = excluded.series_id,
                title = excluded.title,
                description = excluded.description,
                priority = excluded.priority,
                category_id = excluded.category_id,
                type = excluded.type,
                status = excluded.status,
                status_before_trash = excluded.status_before_trash,
                start_at = excluded.start_at,
                due_at = excluded.due_at,
                reminder_at = excluded.reminder_at,
                estimated_hours = excluded.estimated_hours,
                created_at = excluded.created_at,
                updated_at = excluded.updated_at,
                completed_at = excluded.completed_at,
                deleted_at = excluded.deleted_at;
            """;

        Add(command, "$id", task.Id);
        Add(command, "$series_id", task.SeriesId);
        Add(command, "$title", task.Title);
        Add(command, "$description", task.Description);
        Add(command, "$priority", task.Priority);
        Add(command, "$category_id", task.CategoryId);
        Add(command, "$type", task.Type);
        Add(command, "$status", task.Status);
        Add(command, "$status_before_trash", task.StatusBeforeTrash);
        Add(command, "$start_at", task.StartAt);
        Add(command, "$due_at", task.DueAt);
        Add(command, "$reminder_at", task.ReminderAt);
        Add(command, "$estimated_hours", task.EstimatedHours);
        Add(command, "$created_at", task.CreatedAt);
        Add(command, "$updated_at", task.UpdatedAt);
        Add(command, "$completed_at", task.CompletedAt);
        Add(command, "$deleted_at", task.DeletedAt);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task ReplaceTags(SqliteConnection connection, TodoTask task)
    {
        await ExecuteAsync(connection, "delete from task_tags where task_id = $task_id;", ("$task_id", task.Id.ToString()));
        for (var index = 0; index < task.Tags.Count; index++)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "insert into task_tags (task_id, tag, sort_order) values ($task_id, $tag, $sort_order);";
            Add(command, "$task_id", task.Id);
            Add(command, "$tag", task.Tags[index]);
            Add(command, "$sort_order", index + 1);
            await command.ExecuteNonQueryAsync();
        }
    }

    private static async Task ReplaceSubtasks(SqliteConnection connection, TodoTask task)
    {
        await ExecuteAsync(connection, "delete from subtasks where task_id = $task_id;", ("$task_id", task.Id.ToString()));
        foreach (var subtask in task.Subtasks)
        {
            await using var command = connection.CreateCommand();
            command.CommandText =
                "insert into subtasks (id, task_id, text, is_done, sort_order) values ($id, $task_id, $text, $is_done, $sort_order);";
            Add(command, "$id", subtask.Id);
            Add(command, "$task_id", task.Id);
            Add(command, "$text", subtask.Text);
            Add(command, "$is_done", subtask.IsDone ? 1 : 0);
            Add(command, "$sort_order", subtask.SortOrder);
            await command.ExecuteNonQueryAsync();
        }
    }

    private static async Task<Dictionary<Guid, IReadOnlyList<string>>> ReadTags(SqliteConnection connection)
    {
        var rows = new Dictionary<Guid, List<string>>();
        await using var command = connection.CreateCommand();
        command.CommandText = "select task_id, tag from task_tags order by sort_order;";
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var taskId = Guid.Parse(reader.GetString(0));
            if (!rows.TryGetValue(taskId, out var taskTags))
            {
                taskTags = [];
                rows[taskId] = taskTags;
            }

            taskTags.Add(reader.GetString(1));
        }

        return rows.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<string>)pair.Value);
    }

    private static async Task<Dictionary<Guid, IReadOnlyList<SubtaskItem>>> ReadSubtasks(SqliteConnection connection)
    {
        var rows = new Dictionary<Guid, List<SubtaskItem>>();
        await using var command = connection.CreateCommand();
        command.CommandText = "select id, task_id, text, is_done, sort_order from subtasks order by sort_order;";
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var taskId = Guid.Parse(reader.GetString(1));
            if (!rows.TryGetValue(taskId, out var taskSubtasks))
            {
                taskSubtasks = [];
                rows[taskId] = taskSubtasks;
            }

            taskSubtasks.Add(new SubtaskItem(
                Guid.Parse(reader.GetString(0)),
                reader.GetString(2),
                reader.GetInt32(3) == 1,
                reader.GetInt32(4)));
        }

        return rows.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<SubtaskItem>)pair.Value);
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql, params (string Name, object Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var parameter in parameters)
        {
            Add(command, parameter.Name, parameter.Value);
        }

        await command.ExecuteNonQueryAsync();
    }

    private static void Add(SqliteCommand command, string name, object? value)
    {
        command.Parameters.AddWithValue(name, value switch
        {
            null => DBNull.Value,
            Guid guid => guid.ToString(),
            DateTime dateTime => dateTime.ToString("O"),
            Enum enumValue => enumValue.ToString(),
            _ => value
        });
    }

    private static DateTime ReadDateTime(SqliteDataReader reader, string column)
    {
        return DateTime.Parse(reader.GetString(reader.GetOrdinal(column)), null, System.Globalization.DateTimeStyles.RoundtripKind);
    }

    private static Guid? ReadNullableGuid(SqliteDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : Guid.Parse(reader.GetString(ordinal));
    }

    private static DateTime? ReadNullableDateTime(SqliteDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal)
            ? null
            : DateTime.Parse(reader.GetString(ordinal), null, System.Globalization.DateTimeStyles.RoundtripKind);
    }

    private static TEnum? ReadNullableEnum<TEnum>(SqliteDataReader reader, string column)
        where TEnum : struct
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : Enum.Parse<TEnum>(reader.GetString(ordinal));
    }
}
