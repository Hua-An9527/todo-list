namespace TodoList.Core.Tasks;

public sealed record SubtaskItem(
    Guid Id,
    string Text,
    bool IsDone,
    int SortOrder)
{
    public SubtaskItem ResetForNewOccurrence()
    {
        return this with { Id = Guid.NewGuid(), IsDone = false };
    }
}
