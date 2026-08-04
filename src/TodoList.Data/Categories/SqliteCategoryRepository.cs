using Microsoft.Data.Sqlite;
using TodoList.Core.Categories;
using TodoList.Data.Database;

namespace TodoList.Data.Categories;

public sealed class SqliteCategoryRepository
{
    private readonly DatabaseOptions _options;

    public SqliteCategoryRepository(DatabaseOptions options)
    {
        _options = options;
    }

    public async Task<IReadOnlyList<Category>> GetAllAsync()
    {
        await using var connection = new SqliteConnection(_options.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "select id, name, color, sort_order, created_at, updated_at from categories order by sort_order, created_at;";
        var categories = new List<Category>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            categories.Add(new Category(
                Guid.Parse(reader.GetString(0)),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt32(3),
                DateTime.Parse(reader.GetString(4), null, System.Globalization.DateTimeStyles.RoundtripKind),
                DateTime.Parse(reader.GetString(5), null, System.Globalization.DateTimeStyles.RoundtripKind)));
        }

        return categories;
    }

    public async Task SaveAsync(Category category)
    {
        await using var connection = new SqliteConnection(_options.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            insert into categories (id, name, color, sort_order, created_at, updated_at)
            values ($id, $name, $color, $sort_order, $created_at, $updated_at)
            on conflict(id) do update set
                name = excluded.name,
                color = excluded.color,
                sort_order = excluded.sort_order,
                updated_at = excluded.updated_at;
            """;
        Add(command, "$id", category.Id);
        Add(command, "$name", category.Name);
        Add(command, "$color", category.Color);
        Add(command, "$sort_order", category.SortOrder);
        Add(command, "$created_at", category.CreatedAt);
        Add(command, "$updated_at", category.UpdatedAt);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<IReadOnlyList<Guid>> DeleteAsync(Guid categoryId)
    {
        await using var connection = new SqliteConnection(_options.ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var affectedTaskIds = new List<Guid>();

        await using (var select = connection.CreateCommand())
        {
            select.Transaction = (SqliteTransaction)transaction;
            select.CommandText = "select id from tasks where category_id = $category_id order by id;";
            Add(select, "$category_id", categoryId);
            await using var reader = await select.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                affectedTaskIds.Add(Guid.Parse(reader.GetString(0)));
            }
        }

        await using (var clear = connection.CreateCommand())
        {
            clear.Transaction = (SqliteTransaction)transaction;
            clear.CommandText = "update tasks set category_id = null where category_id = $category_id;";
            Add(clear, "$category_id", categoryId);
            await clear.ExecuteNonQueryAsync();
        }

        await using (var delete = connection.CreateCommand())
        {
            delete.Transaction = (SqliteTransaction)transaction;
            delete.CommandText = "delete from categories where id = $id;";
            Add(delete, "$id", categoryId);
            await delete.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
        return affectedTaskIds;
    }

    private static void Add(SqliteCommand command, string name, object value)
    {
        command.Parameters.AddWithValue(name, value switch
        {
            Guid guid => guid.ToString(),
            DateTime dateTime => dateTime.ToString("O"),
            _ => value
        });
    }
}
