using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace TodoList.Data.Database;

public static class DatabaseInitializer
{
    private static readonly (string Id, string Name, string Color, int SortOrder)[] DefaultCategories =
    [
        ("11111111-1111-1111-1111-111111111111", "工作", "#5b5ce2", 1),
        ("22222222-2222-2222-2222-222222222222", "个人", "#22c55e", 2),
        ("33333333-3333-3333-3333-333333333333", "学习", "#f59e0b", 3)
    ];

    public static async Task InitializeAsync(DatabaseOptions options)
    {
        var directory = Path.GetDirectoryName(options.DatabasePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var connection = new SqliteConnection(options.ConnectionString);
        await connection.OpenAsync();

        var tasksExisted = await TableExists(connection, "tasks");
        var categoriesExisted = await TableExists(connection, "categories");
        if (tasksExisted)
        {
            await MigrateTasksWithoutArchivedState(connection);
            await MigrateTasksWithoutInProgressState(connection);
            await MigrateLegacyTaskCategories(connection, seedDefaults: !categoriesExisted);
        }

        foreach (var sql in SchemaStatements)
        {
            await ExecuteAsync(connection, sql);
        }

        if (!categoriesExisted)
        {
            await SeedDefaultCategories(connection);
        }

        await MigrateWidgetStatesWithoutOpacity(connection);
        await ExecuteAsync(connection, "delete from task_tags where task_id not in (select id from tasks);");
        await ExecuteAsync(connection, "delete from subtasks where task_id not in (select id from tasks);");
    }

    private static readonly string[] SchemaStatements =
    [
        """
        create table if not exists categories (
            id text primary key,
            name text not null collate nocase unique,
            color text not null,
            sort_order integer not null,
            created_at text not null,
            updated_at text not null
        );
        """,
        """
        create table if not exists tasks (
            id text primary key,
            series_id text not null,
            title text not null,
            description text not null,
            priority text not null,
            category_id text null,
            type text not null,
            status text not null,
            status_before_trash text null,
            start_at text not null,
            due_at text not null,
            reminder_at text null,
            estimated_hours real not null,
            created_at text not null,
            updated_at text not null,
            completed_at text null,
            deleted_at text null,
            foreign key(category_id) references categories(id) on delete set null
        );
        """,
        """
        create table if not exists subtasks (
            id text primary key,
            task_id text not null,
            text text not null,
            is_done integer not null,
            sort_order integer not null,
            foreign key(task_id) references tasks(id) on delete cascade
        );
        """,
        """
        create table if not exists task_tags (
            task_id text not null,
            tag text not null,
            sort_order integer not null,
            primary key(task_id, tag),
            foreign key(task_id) references tasks(id) on delete cascade
        );
        """,
        """
        create table if not exists notes (
            id text primary key,
            title text not null,
            body text not null,
            sort_order integer not null,
            created_at text not null,
            updated_at text not null
        );
        """,
        """
        create table if not exists settings (
            key text primary key,
            value text not null
        );
        """,
        """
        create table if not exists backup_logs (
            id text primary key,
            source_path text not null,
            backup_path text not null,
            created_at text not null
        );
        """,
        """
        create table if not exists reminder_logs (
            task_id text primary key,
            reminded_at text not null
        );
        """,
        """
        create table if not exists widget_states (
            widget_key text primary key,
            layer_mode text not null,
            is_position_locked integer not null,
            left integer not null,
            top integer not null,
            width integer not null,
            height integer not null,
            updated_at text not null
        );
        """
    ];

    private static async Task MigrateTasksWithoutArchivedState(SqliteConnection connection)
    {
        var columns = await ReadColumnNames(connection, "tasks");
        if (!columns.Contains("archived_at"))
        {
            await ExecuteAsync(connection, "delete from tasks where status = 'Archived';");
            await ExecuteAsync(connection, "update tasks set status_before_trash = null where status_before_trash = 'Archived';");
            return;
        }

        var hasCategoryId = columns.Contains("category_id");
        var categoryDefinition = hasCategoryId
            ? "category_id text null,"
            : "category_name text not null, category_color text not null,";
        var categoryColumns = hasCategoryId ? "category_id" : "category_name, category_color";

        using var transaction = connection.BeginTransaction();
        try
        {
            await ExecuteAsync(connection, "drop table if exists tasks_without_archived;", transaction);
            await ExecuteAsync(connection,
                $"""
                create table tasks_without_archived (
                    id text primary key,
                    series_id text not null,
                    title text not null,
                    description text not null,
                    priority text not null,
                    {categoryDefinition}
                    type text not null,
                    status text not null,
                    status_before_trash text null,
                    start_at text not null,
                    due_at text not null,
                    reminder_at text null,
                    estimated_hours real not null,
                    created_at text not null,
                    updated_at text not null,
                    completed_at text null,
                    deleted_at text null
                );
                """, transaction);
            await ExecuteAsync(connection,
                $"""
                insert into tasks_without_archived (
                    id, series_id, title, description, priority, {categoryColumns},
                    type, status, status_before_trash, start_at, due_at, reminder_at,
                    estimated_hours, created_at, updated_at, completed_at, deleted_at
                )
                select
                    id, series_id, title, description, priority, {categoryColumns},
                    type, status,
                    case when status_before_trash = 'Archived' then null else status_before_trash end,
                    start_at, due_at, reminder_at, estimated_hours, created_at, updated_at,
                    completed_at, deleted_at
                from tasks
                where status <> 'Archived';
                """, transaction);
            await ExecuteAsync(connection, "drop table tasks;", transaction);
            await ExecuteAsync(connection, "alter table tasks_without_archived rename to tasks;", transaction);
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static async Task MigrateTasksWithoutInProgressState(SqliteConnection connection)
    {
        using var transaction = connection.BeginTransaction();
        try
        {
            await ExecuteAsync(connection, "update tasks set status = 'Pending' where status = 'InProgress';", transaction);
            await ExecuteAsync(connection, "update tasks set status_before_trash = 'Pending' where status_before_trash = 'InProgress';", transaction);
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static async Task MigrateLegacyTaskCategories(SqliteConnection connection, bool seedDefaults)
    {
        var columns = await ReadColumnNames(connection, "tasks");
        if (!columns.Contains("category_name") || !columns.Contains("category_color"))
        {
            return;
        }

        using var transaction = connection.BeginTransaction();
        try
        {
            await ExecuteAsync(connection, SchemaStatements[0], transaction);
            if (seedDefaults)
            {
                await SeedDefaultCategories(connection, transaction);
            }

            var categoryNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var nextSortOrder = 1;
            await using (var existingCommand = connection.CreateCommand())
            {
                existingCommand.Transaction = transaction;
                existingCommand.CommandText = "select name, sort_order from categories;";
                await using var reader = await existingCommand.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    categoryNames.Add(reader.GetString(0));
                    nextSortOrder = Math.Max(nextSortOrder, reader.GetInt32(1) + 1);
                }
            }

            var legacyCategories = new List<(string Name, string Color)>();
            await using (var legacyCommand = connection.CreateCommand())
            {
                legacyCommand.Transaction = transaction;
                legacyCommand.CommandText =
                    "select category_name, category_color from tasks order by created_at, rowid;";
                await using var reader = await legacyCommand.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var name = reader.IsDBNull(0) ? "" : reader.GetString(0).Trim();
                    if (string.IsNullOrWhiteSpace(name) || categoryNames.Contains(name))
                    {
                        continue;
                    }

                    var color = reader.IsDBNull(1) ? "#5b5ce2" : reader.GetString(1);
                    if (!Regex.IsMatch(color, "^#[0-9a-fA-F]{6}$", RegexOptions.CultureInvariant))
                    {
                        color = "#5b5ce2";
                    }

                    categoryNames.Add(name);
                    legacyCategories.Add((name, color));
                }
            }

            foreach (var legacy in legacyCategories)
            {
                await InsertCategory(connection, transaction, Guid.NewGuid().ToString(), legacy.Name, legacy.Color, nextSortOrder++, DateTime.UtcNow);
            }

            await ExecuteAsync(connection, "drop table if exists tasks_normalized;", transaction);
            await ExecuteAsync(connection, SchemaStatements[1].Replace("if not exists tasks", "tasks_normalized"), transaction);
            await ExecuteAsync(connection,
                """
                insert into tasks_normalized (
                    id, series_id, title, description, priority, category_id,
                    type, status, status_before_trash, start_at, due_at, reminder_at,
                    estimated_hours, created_at, updated_at, completed_at, deleted_at
                )
                select
                    t.id, t.series_id, t.title, t.description, t.priority,
                    case
                        when trim(t.category_name) = '' then null
                        else (select c.id from categories c where c.name = trim(t.category_name) collate nocase limit 1)
                    end,
                    t.type, t.status, t.status_before_trash, t.start_at, t.due_at, t.reminder_at,
                    t.estimated_hours, t.created_at, t.updated_at, t.completed_at, t.deleted_at
                from tasks t;
                """, transaction);
            await ExecuteAsync(connection, "drop table tasks;", transaction);
            await ExecuteAsync(connection, "alter table tasks_normalized rename to tasks;", transaction);
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static async Task SeedDefaultCategories(SqliteConnection connection, SqliteTransaction? transaction = null)
    {
        var timestamp = DateTime.UtcNow;
        foreach (var category in DefaultCategories)
        {
            await InsertCategory(
                connection,
                transaction,
                category.Id,
                category.Name,
                category.Color,
                category.SortOrder,
                timestamp,
                ignoreNameConflict: true);
        }
    }

    private static async Task InsertCategory(
        SqliteConnection connection,
        SqliteTransaction? transaction,
        string id,
        string name,
        string color,
        int sortOrder,
        DateTime timestamp,
        bool ignoreNameConflict = false)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            $"""
            insert into categories (id, name, color, sort_order, created_at, updated_at)
            values ($id, $name, $color, $sort_order, $created_at, $updated_at)
            {(ignoreNameConflict ? "on conflict(name) do nothing" : "")};
            """;
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$color", color);
        command.Parameters.AddWithValue("$sort_order", sortOrder);
        command.Parameters.AddWithValue("$created_at", timestamp.ToString("O"));
        command.Parameters.AddWithValue("$updated_at", timestamp.ToString("O"));
        await command.ExecuteNonQueryAsync();
    }

    private static async Task MigrateWidgetStatesWithoutOpacity(SqliteConnection connection)
    {
        var columns = await ReadColumnNames(connection, "widget_states");
        if (!columns.Contains("opacity"))
        {
            return;
        }

        using var transaction = connection.BeginTransaction();
        try
        {
            foreach (var sql in WidgetStateMigrationStatements)
            {
                await ExecuteAsync(connection, sql, transaction);
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static readonly string[] WidgetStateMigrationStatements =
    [
        "drop table if exists widget_states_new;",
        """
        create table widget_states_new (
            widget_key text primary key,
            layer_mode text not null,
            is_position_locked integer not null,
            left integer not null,
            top integer not null,
            width integer not null,
            height integer not null,
            updated_at text not null
        );
        """,
        """
        insert into widget_states_new (
            widget_key, layer_mode, is_position_locked, left, top, width, height, updated_at
        )
        select widget_key, layer_mode, is_position_locked, left, top, width, height, updated_at
        from widget_states;
        """,
        "drop table widget_states;",
        "alter table widget_states_new rename to widget_states;"
    ];

    private static async Task<bool> TableExists(SqliteConnection connection, string tableName)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "select count(*) from sqlite_master where type = 'table' and name = $name;";
        command.Parameters.AddWithValue("$name", tableName);
        return Convert.ToInt32(await command.ExecuteScalarAsync()) > 0;
    }

    private static async Task<IReadOnlyList<string>> ReadColumnNames(SqliteConnection connection, string tableName)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"pragma table_info({tableName});";
        var names = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            names.Add(reader.GetString(1));
        }

        return names;
    }

    private static async Task ExecuteAsync(
        SqliteConnection connection,
        string sql,
        SqliteTransaction? transaction = null)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}
