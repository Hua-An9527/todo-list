using Microsoft.Data.Sqlite;
using TodoList.Core.Notes;
using TodoList.Data.Database;

namespace TodoList.Data.Notes;

public sealed class SqliteNoteRepository
{
    private readonly DatabaseOptions _options;

    public SqliteNoteRepository(DatabaseOptions options)
    {
        _options = options;
    }

    public async Task SaveAsync(Note note)
    {
        await using var connection = new SqliteConnection(_options.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            insert into notes (id, title, body, sort_order, created_at, updated_at)
            values ($id, $title, $body, $sort_order, $created_at, $updated_at)
            on conflict(id) do update set
                title = excluded.title,
                body = excluded.body,
                sort_order = excluded.sort_order,
                created_at = excluded.created_at,
                updated_at = excluded.updated_at;
            """;
        Add(command, "$id", note.Id);
        Add(command, "$title", note.Title);
        Add(command, "$body", note.Body);
        Add(command, "$sort_order", note.SortOrder);
        Add(command, "$created_at", note.CreatedAt);
        Add(command, "$updated_at", note.UpdatedAt);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<IReadOnlyList<Note>> GetAllAsync()
    {
        await using var connection = new SqliteConnection(_options.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "select id, title, body, sort_order, created_at, updated_at from notes order by sort_order;";
        await using var reader = await command.ExecuteReaderAsync();
        var notes = new List<Note>();

        while (await reader.ReadAsync())
        {
            notes.Add(new Note(
                Guid.Parse(reader.GetString(0)),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt32(3),
                DateTime.Parse(reader.GetString(4), null, System.Globalization.DateTimeStyles.RoundtripKind),
                DateTime.Parse(reader.GetString(5), null, System.Globalization.DateTimeStyles.RoundtripKind)));
        }

        return notes;
    }

    public async Task DeleteAsync(Guid noteId)
    {
        await using var connection = new SqliteConnection(_options.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "delete from notes where id = $id;";
        Add(command, "$id", noteId);
        await command.ExecuteNonQueryAsync();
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
