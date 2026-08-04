using TodoList.Core.Notes;

namespace TodoList.Core.Tests;

public sealed class NoteServiceTests
{
    [Fact]
    public void Cannot_add_more_than_twenty_notes()
    {
        var notes = Enumerable.Range(1, 20)
            .Select(i => new Note(Guid.NewGuid(), $"便签{i}", "", i, DateTime.UtcNow, DateTime.UtcNow))
            .ToArray();

        var result = NoteService.CanAddNote(notes);

        Assert.False(result.CanAdd);
        Assert.Equal("便签最多只能创建 20 个。", result.Message);
    }
}
