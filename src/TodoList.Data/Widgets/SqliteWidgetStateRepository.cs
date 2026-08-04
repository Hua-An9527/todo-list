using Microsoft.Data.Sqlite;
using TodoList.Core.Widgets;
using TodoList.Data.Database;

namespace TodoList.Data.Widgets;

public sealed class SqliteWidgetStateRepository
{
    private readonly DatabaseOptions _options;

    public SqliteWidgetStateRepository(DatabaseOptions options)
    {
        _options = options;
    }

    public async Task<WidgetState?> GetAsync(string widgetKey)
    {
        await using var connection = new SqliteConnection(_options.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "select widget_key, layer_mode, is_position_locked, left, top, width, height, updated_at from widget_states where widget_key = $widget_key;";
        command.Parameters.AddWithValue("$widget_key", widgetKey);
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new WidgetState(
            reader.GetString(reader.GetOrdinal("widget_key")),
            Enum.Parse<WidgetLayerMode>(reader.GetString(reader.GetOrdinal("layer_mode"))),
            reader.GetInt32(reader.GetOrdinal("is_position_locked")) == 1,
            reader.GetInt32(reader.GetOrdinal("left")),
            reader.GetInt32(reader.GetOrdinal("top")),
            reader.GetInt32(reader.GetOrdinal("width")),
            reader.GetInt32(reader.GetOrdinal("height")),
            DateTime.Parse(reader.GetString(reader.GetOrdinal("updated_at")), null, System.Globalization.DateTimeStyles.RoundtripKind));
    }

    public async Task SaveAsync(WidgetState state)
    {
        await using var connection = new SqliteConnection(_options.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            insert into widget_states (
                widget_key, layer_mode, is_position_locked, left, top, width, height, updated_at
            ) values (
                $widget_key, $layer_mode, $is_position_locked, $left, $top, $width, $height, $updated_at
            )
            on conflict(widget_key) do update set
                layer_mode = excluded.layer_mode,
                is_position_locked = excluded.is_position_locked,
                left = excluded.left,
                top = excluded.top,
                width = excluded.width,
                height = excluded.height,
                updated_at = excluded.updated_at;
            """;
        command.Parameters.AddWithValue("$widget_key", state.WidgetKey);
        command.Parameters.AddWithValue("$layer_mode", state.LayerMode.ToString());
        command.Parameters.AddWithValue("$is_position_locked", state.IsPositionLocked ? 1 : 0);
        command.Parameters.AddWithValue("$left", state.Left);
        command.Parameters.AddWithValue("$top", state.Top);
        command.Parameters.AddWithValue("$width", state.Width);
        command.Parameters.AddWithValue("$height", state.Height);
        command.Parameters.AddWithValue("$updated_at", state.UpdatedAt.ToString("O"));
        await command.ExecuteNonQueryAsync();
    }
}
