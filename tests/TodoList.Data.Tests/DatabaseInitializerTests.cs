using Microsoft.Data.Sqlite;
using TodoList.Data.Database;

namespace TodoList.Data.Tests;

public sealed class DatabaseInitializerTests
{
    [Fact]
    public async Task Initialize_creates_first_version_tables()
    {
        var path = TestDatabasePath.Create();
        var options = new DatabaseOptions(path);

        await DatabaseInitializer.InitializeAsync(options);

        await using var connection = new SqliteConnection(options.ConnectionString);
        await connection.OpenAsync();
        var tables = await ReadTableNames(connection);

        Assert.Contains("tasks", tables);
        Assert.Contains("subtasks", tables);
        Assert.Contains("task_tags", tables);
        Assert.Contains("notes", tables);
        Assert.Contains("settings", tables);
        Assert.Contains("backup_logs", tables);
        Assert.Contains("reminder_logs", tables);
        Assert.Contains("widget_states", tables);
        Assert.Contains("categories", tables);

        var taskColumns = await ReadColumnNames(connection, "tasks");
        Assert.DoesNotContain("archived_at", taskColumns);
        Assert.DoesNotContain("category_name", taskColumns);
        Assert.DoesNotContain("category_color", taskColumns);
        Assert.Contains("category_id", taskColumns);
        Assert.Equal(["工作", "个人", "学习"], await ReadCategoryNames(connection));
    }

    [Fact]
    public async Task Initialize_does_not_recreate_a_deleted_default_category()
    {
        var path = TestDatabasePath.Create();
        var options = new DatabaseOptions(path);
        await DatabaseInitializer.InitializeAsync(options);

        await using (var connection = new SqliteConnection(options.ConnectionString))
        {
            await connection.OpenAsync();
            await ExecuteAsync(connection, "delete from categories where name = '工作';");
        }

        await DatabaseInitializer.InitializeAsync(options);

        await using var reopened = new SqliteConnection(options.ConnectionString);
        await reopened.OpenAsync();
        Assert.Equal(["个人", "学习"], await ReadCategoryNames(reopened));
    }

    [Fact]
    public async Task Initialize_migrates_legacy_task_categories_to_nullable_category_ids()
    {
        var path = TestDatabasePath.Create();
        var options = new DatabaseOptions(path);
        await CreateLegacyTasksTableWithCategories(options);

        await DatabaseInitializer.InitializeAsync(options);

        await using var connection = new SqliteConnection(options.ConnectionString);
        await connection.OpenAsync();
        var columns = await ReadColumnNames(connection, "tasks");
        Assert.Contains("category_id", columns);
        Assert.DoesNotContain("category_name", columns);
        Assert.DoesNotContain("category_color", columns);

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            select t.title, c.name, c.color
            from tasks t
            left join categories c on c.id = t.category_id
            order by t.title;
            """;
        await using var reader = await command.ExecuteReaderAsync();

        Assert.True(await reader.ReadAsync());
        Assert.Equal("blank", reader.GetString(0));
        Assert.True(reader.IsDBNull(1));
        Assert.True(reader.IsDBNull(2));

        Assert.True(await reader.ReadAsync());
        Assert.Equal("custom", reader.GetString(0));
        Assert.Equal("项目A", reader.GetString(1));
        Assert.Equal("#123456", reader.GetString(2));

        Assert.True(await reader.ReadAsync());
        Assert.Equal("work", reader.GetString(0));
        Assert.Equal("工作", reader.GetString(1));
        Assert.Equal("#5b5ce2", reader.GetString(2));
        Assert.False(await reader.ReadAsync());
    }

    [Fact]
    public async Task Initialize_rolls_back_task_category_migration_when_category_insert_fails()
    {
        var path = TestDatabasePath.Create();
        var options = new DatabaseOptions(path);
        await CreateLegacyTasksTableWithCategories(options);

        await using (var connection = new SqliteConnection(options.ConnectionString))
        {
            await connection.OpenAsync();
            await ExecuteAsync(connection,
                """
                create table categories (
                    id text primary key,
                    name text not null collate nocase unique,
                    color text not null,
                    sort_order integer not null,
                    created_at text not null,
                    updated_at text not null
                );
                create trigger reject_category_insert
                before insert on categories
                begin
                    select raise(abort, 'category insert rejected');
                end;
                """);
        }

        await Assert.ThrowsAsync<SqliteException>(() => DatabaseInitializer.InitializeAsync(options));

        await using var reopened = new SqliteConnection(options.ConnectionString);
        await reopened.OpenAsync();
        var columns = await ReadColumnNames(reopened, "tasks");
        Assert.Contains("category_name", columns);
        Assert.Contains("category_color", columns);
        Assert.DoesNotContain("category_id", columns);
        Assert.Equal(["blank", "custom", "work"], await ReadTaskTitles(reopened));
    }

    [Fact]
    public async Task Initialize_migrates_old_archived_tasks_out_of_the_database()
    {
        var path = TestDatabasePath.Create();
        var options = new DatabaseOptions(path);
        await CreateOldTasksTableWithArchivedRows(options);

        await DatabaseInitializer.InitializeAsync(options);

        await using var connection = new SqliteConnection(options.ConnectionString);
        await connection.OpenAsync();
        var taskColumns = await ReadColumnNames(connection, "tasks");

        Assert.DoesNotContain("archived_at", taskColumns);
        Assert.Equal(["active-task"], await ReadTaskTitles(connection));
    }

    [Fact]
    public async Task Initialize_removes_widget_opacity_and_preserves_other_state()
    {
        var path = TestDatabasePath.Create();
        var options = new DatabaseOptions(path);
        await CreateOldWidgetStatesTableWithOpacity(options);

        await DatabaseInitializer.InitializeAsync(options);

        await using var connection = new SqliteConnection(options.ConnectionString);
        await connection.OpenAsync();
        var columns = await ReadColumnNames(connection, "widget_states");

        Assert.DoesNotContain("opacity", columns);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            select widget_key, layer_mode, is_position_locked, left, top, width, height, updated_at
            from widget_states
            where widget_key = 'today_tasks';
            """;
        await using var reader = await command.ExecuteReaderAsync();

        Assert.True(await reader.ReadAsync());
        Assert.Equal("today_tasks", reader.GetString(0));
        Assert.Equal("Desktop", reader.GetString(1));
        Assert.Equal(1, reader.GetInt32(2));
        Assert.Equal(80, reader.GetInt32(3));
        Assert.Equal(96, reader.GetInt32(4));
        Assert.Equal(340, reader.GetInt32(5));
        Assert.Equal(420, reader.GetInt32(6));
        Assert.Equal("2026-08-02T10:00:00.0000000", reader.GetString(7));
    }

    [Fact]
    public async Task Initialize_rolls_back_widget_migration_when_legacy_state_is_invalid()
    {
        var path = TestDatabasePath.Create();
        var options = new DatabaseOptions(path);
        await CreateOldWidgetStatesTableWithNullLayerMode(options);

        await Assert.ThrowsAsync<SqliteException>(() => DatabaseInitializer.InitializeAsync(options));

        await using var connection = new SqliteConnection(options.ConnectionString);
        await connection.OpenAsync();

        Assert.Contains("opacity", await ReadColumnNames(connection, "widget_states"));

        await using (var command = connection.CreateCommand())
        {
            command.CommandText =
                """
                select widget_key, opacity
                from widget_states;
                """;
            await using var reader = await command.ExecuteReaderAsync();

            Assert.True(await reader.ReadAsync());
            Assert.Equal("invalid_widget", reader.GetString(0));
            Assert.Equal(0.64, reader.GetDouble(1));
            Assert.False(await reader.ReadAsync());
        }

        Assert.DoesNotContain("widget_states_new", await ReadTableNames(connection));
    }

    [Fact]
    public async Task Initialize_migrates_in_progress_statuses_to_pending()
    {
        var path = TestDatabasePath.Create();
        var options = new DatabaseOptions(path);
        await DatabaseInitializer.InitializeAsync(options);

        await using (var connection = new SqliteConnection(options.ConnectionString))
        {
            await connection.OpenAsync();
            await InsertCurrentTask(connection, "legacy-active", "InProgress", null);
            await InsertCurrentTask(connection, "legacy-trash", "Trash", "InProgress");
        }

        await DatabaseInitializer.InitializeAsync(options);

        await using var migratedConnection = new SqliteConnection(options.ConnectionString);
        await migratedConnection.OpenAsync();
        await using var command = migratedConnection.CreateCommand();
        command.CommandText =
            "select title, status, status_before_trash from tasks order by title;";
        await using var reader = await command.ExecuteReaderAsync();

        Assert.True(await reader.ReadAsync());
        Assert.Equal("legacy-active", reader.GetString(0));
        Assert.Equal("Pending", reader.GetString(1));
        Assert.True(reader.IsDBNull(2));

        Assert.True(await reader.ReadAsync());
        Assert.Equal("legacy-trash", reader.GetString(0));
        Assert.Equal("Trash", reader.GetString(1));
        Assert.Equal("Pending", reader.GetString(2));
        Assert.False(await reader.ReadAsync());
    }

    private static async Task CreateOldTasksTableWithArchivedRows(DatabaseOptions options)
    {
        await using var connection = new SqliteConnection(options.ConnectionString);
        await connection.OpenAsync();
        await ExecuteAsync(connection,
            """
            create table tasks (
                id text primary key,
                series_id text not null,
                title text not null,
                description text not null,
                priority text not null,
                category_name text not null,
                category_color text not null,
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
                archived_at text null,
                deleted_at text null
            );
            """);
        await InsertOldTask(connection, "archived-task", "Archived");
        await InsertOldTask(connection, "active-task", "Pending");
    }

    private static async Task CreateLegacyTasksTableWithCategories(DatabaseOptions options)
    {
        await using var connection = new SqliteConnection(options.ConnectionString);
        await connection.OpenAsync();
        await ExecuteAsync(connection,
            """
            create table tasks (
                id text primary key,
                series_id text not null,
                title text not null,
                description text not null,
                priority text not null,
                category_name text not null,
                category_color text not null,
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
            """);
        await InsertLegacyCategoryTask(connection, "work", "工作", "#999999", 1);
        await InsertLegacyCategoryTask(connection, "custom", "项目A", "#123456", 2);
        await InsertLegacyCategoryTask(connection, "blank", "  ", "#000000", 3);
    }

    private static async Task CreateOldWidgetStatesTableWithOpacity(DatabaseOptions options)
    {
        await using var connection = new SqliteConnection(options.ConnectionString);
        await connection.OpenAsync();
        await ExecuteAsync(connection,
            """
            create table widget_states (
                widget_key text primary key,
                opacity real not null,
                layer_mode text not null,
                is_position_locked integer not null,
                left integer not null,
                top integer not null,
                width integer not null,
                height integer not null,
                updated_at text not null
            );
            insert into widget_states (
                widget_key, opacity, layer_mode, is_position_locked, left, top, width, height, updated_at
            ) values (
                'today_tasks', 0.72, 'Desktop', 1, 80, 96, 340, 420, '2026-08-02T10:00:00.0000000'
            );
            """);
    }

    private static async Task CreateOldWidgetStatesTableWithNullLayerMode(DatabaseOptions options)
    {
        await using var connection = new SqliteConnection(options.ConnectionString);
        await connection.OpenAsync();
        await ExecuteAsync(connection,
            """
            create table widget_states (
                widget_key text primary key,
                opacity real not null,
                layer_mode text null,
                is_position_locked integer not null,
                left integer not null,
                top integer not null,
                width integer not null,
                height integer not null,
                updated_at text not null
            );
            insert into widget_states (
                widget_key, opacity, layer_mode, is_position_locked, left, top, width, height, updated_at
            ) values (
                'invalid_widget', 0.64, null, 0, 40, 48, 320, 360, '2026-08-02T11:00:00.0000000'
            );
            """);
    }

    private static async Task InsertOldTask(SqliteConnection connection, string title, string status)
    {
        var timestamp = new DateTime(2026, 8, 2, 9, 0, 0).ToString("O");
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            insert into tasks (
                id, series_id, title, description, priority, category_name, category_color,
                type, status, status_before_trash, start_at, due_at, reminder_at,
                estimated_hours, created_at, updated_at, completed_at, archived_at, deleted_at
            ) values (
                $id, $series_id, $title, '', 'P2', 'work', '#5b5ce2',
                'OneTime', $status, null, $start_at, $due_at, null,
                0, $created_at, $updated_at, null, $archived_at, null
            );
            """;
        command.Parameters.AddWithValue("$id", Guid.NewGuid().ToString());
        command.Parameters.AddWithValue("$series_id", Guid.NewGuid().ToString());
        command.Parameters.AddWithValue("$title", title);
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$start_at", timestamp);
        command.Parameters.AddWithValue("$due_at", timestamp);
        command.Parameters.AddWithValue("$created_at", timestamp);
        command.Parameters.AddWithValue("$updated_at", timestamp);
        command.Parameters.AddWithValue("$archived_at", status == "Archived" ? timestamp : DBNull.Value);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task InsertCurrentTask(
        SqliteConnection connection,
        string title,
        string status,
        string? statusBeforeTrash)
    {
        var timestamp = new DateTime(2026, 8, 2, 9, 0, 0).ToString("O");
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            insert into tasks (
                id, series_id, title, description, priority, category_id,
                type, status, status_before_trash, start_at, due_at, reminder_at,
                estimated_hours, created_at, updated_at, completed_at, deleted_at
            ) values (
                $id, $series_id, $title, '', 'P2', null,
                'OneTime', $status, $status_before_trash, $start_at, $due_at, null,
                0, $created_at, $updated_at, null, $deleted_at
            );
            """;
        command.Parameters.AddWithValue("$id", Guid.NewGuid().ToString());
        command.Parameters.AddWithValue("$series_id", Guid.NewGuid().ToString());
        command.Parameters.AddWithValue("$title", title);
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$status_before_trash", (object?)statusBeforeTrash ?? DBNull.Value);
        command.Parameters.AddWithValue("$start_at", timestamp);
        command.Parameters.AddWithValue("$due_at", timestamp);
        command.Parameters.AddWithValue("$created_at", timestamp);
        command.Parameters.AddWithValue("$updated_at", timestamp);
        command.Parameters.AddWithValue("$deleted_at", status == "Trash" ? timestamp : DBNull.Value);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task InsertLegacyCategoryTask(
        SqliteConnection connection,
        string title,
        string categoryName,
        string categoryColor,
        int minuteOffset)
    {
        var timestamp = new DateTime(2026, 8, 2, 9, minuteOffset, 0).ToString("O");
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            insert into tasks (
                id, series_id, title, description, priority, category_name, category_color,
                type, status, status_before_trash, start_at, due_at, reminder_at,
                estimated_hours, created_at, updated_at, completed_at, deleted_at
            ) values (
                $id, $series_id, $title, '', 'P2', $category_name, $category_color,
                'OneTime', 'Pending', null, $timestamp, $timestamp, null,
                0, $timestamp, $timestamp, null, null
            );
            """;
        command.Parameters.AddWithValue("$id", Guid.NewGuid().ToString());
        command.Parameters.AddWithValue("$series_id", Guid.NewGuid().ToString());
        command.Parameters.AddWithValue("$title", title);
        command.Parameters.AddWithValue("$category_name", categoryName);
        command.Parameters.AddWithValue("$category_color", categoryColor);
        command.Parameters.AddWithValue("$timestamp", timestamp);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<IReadOnlyList<string>> ReadTableNames(SqliteConnection connection)
    {
        var command = connection.CreateCommand();
        command.CommandText = "select name from sqlite_master where type = 'table' order by name;";
        var names = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }

    private static async Task<IReadOnlyList<string>> ReadColumnNames(SqliteConnection connection, string tableName)
    {
        var command = connection.CreateCommand();
        command.CommandText = $"pragma table_info({tableName});";
        var names = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            names.Add(reader.GetString(1));
        }

        return names;
    }

    private static async Task<IReadOnlyList<string>> ReadTaskTitles(SqliteConnection connection)
    {
        var command = connection.CreateCommand();
        command.CommandText = "select title from tasks order by title;";
        var titles = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            titles.Add(reader.GetString(0));
        }

        return titles;
    }

    private static async Task<IReadOnlyList<string>> ReadCategoryNames(SqliteConnection connection)
    {
        var command = connection.CreateCommand();
        command.CommandText = "select name from categories order by sort_order, created_at;";
        var names = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}
