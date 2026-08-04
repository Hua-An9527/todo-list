using TodoList.Core.Tasks;

namespace TodoList.Core.Tests;

public sealed class TodoTaskStatusTests
{
    [Fact]
    public void Task_status_model_contains_only_supported_states()
    {
        Assert.DoesNotContain("Archived", Enum.GetNames<TodoTaskStatus>());
        Assert.DoesNotContain("InProgress", Enum.GetNames<TodoTaskStatus>());
    }
}
