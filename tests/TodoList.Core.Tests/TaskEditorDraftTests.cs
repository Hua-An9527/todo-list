using TodoList.Core.Tasks;

namespace TodoList.Core.Tests;

public sealed class TaskEditorDraftTests
{
    [Fact]
    public void Parse_tags_splits_commas_trims_and_removes_duplicates()
    {
        var tags = TaskEditorDraft.ParseTags("合同, 客户A，合同,  法务  ");

        Assert.Equal(["合同", "客户A", "法务"], tags);
    }

    [Fact]
    public void Parse_subtasks_creates_ordered_items_from_non_empty_lines()
    {
        var subtasks = TaskEditorDraft.ParseSubtasks("核对金额\r\n\r\n发送法务\n归档");

        Assert.Equal(["核对金额", "发送法务", "归档"], subtasks.Select(item => item.Text));
        Assert.Equal([1, 2, 3], subtasks.Select(item => item.SortOrder));
        Assert.All(subtasks, item => Assert.False(item.IsDone));
    }
}
