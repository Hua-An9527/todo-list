using TodoList.Core.Notes;
using TodoList.Data.Database;
using TodoList.Data.Notes;

namespace TodoList.Data.Tests;

public sealed class SqliteNoteRepositoryTests
{
    [Fact]
    public async Task Save_and_load_round_trips_notes()
    {
        var options = new DatabaseOptions(TestDatabasePath.Create());
        await DatabaseInitializer.InitializeAsync(options);
        var repository = new SqliteNoteRepository(options);
        var note = new Note(
            Guid.NewGuid(),
            "会议纪要",
            "- 客户希望本周确认合同",
            1,
            new DateTime(2026, 8, 2, 8, 0, 0),
            new DateTime(2026, 8, 2, 9, 0, 0));

        await repository.SaveAsync(note);

        var loaded = Assert.Single(await repository.GetAllAsync());
        Assert.Equal(note.Title, loaded.Title);
        Assert.Equal(note.Body, loaded.Body);
        Assert.Equal(1, loaded.SortOrder);
    }

    [Fact]
    public async Task Delete_removes_only_selected_note()
    {
        var options = new DatabaseOptions(TestDatabasePath.Create());
        await DatabaseInitializer.InitializeAsync(options);
        var repository = new SqliteNoteRepository(options);
        var now = new DateTime(2026, 8, 4, 13, 30, 0);
        var deleted = new Note(Guid.NewGuid(), "删除", "需要删除", 1, now, now);
        var retained = new Note(Guid.NewGuid(), "保留", "需要保留", 2, now, now);
        await repository.SaveAsync(deleted);
        await repository.SaveAsync(retained);

        await repository.DeleteAsync(deleted.Id);

        var loaded = Assert.Single(await repository.GetAllAsync());
        Assert.Equal(retained.Id, loaded.Id);
    }
}
