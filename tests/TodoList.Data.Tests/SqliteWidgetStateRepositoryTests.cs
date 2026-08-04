using TodoList.Core.Widgets;
using TodoList.Data.Database;
using TodoList.Data.Widgets;

namespace TodoList.Data.Tests;

public sealed class SqliteWidgetStateRepositoryTests
{
    [Fact]
    public async Task Save_and_load_round_trips_widget_state()
    {
        var options = new DatabaseOptions(TestDatabasePath.Create());
        await DatabaseInitializer.InitializeAsync(options);
        var repository = new SqliteWidgetStateRepository(options);
        var state = new WidgetState(
            "today",
            WidgetLayerMode.Desktop,
            IsPositionLocked: true,
            Left: 80,
            Top: 96,
            Width: 320,
            Height: 380,
            UpdatedAt: new DateTime(2026, 8, 2, 10, 0, 0));

        await repository.SaveAsync(state);

        var loaded = await repository.GetAsync("today");
        Assert.Equal(state, loaded);
    }
}
