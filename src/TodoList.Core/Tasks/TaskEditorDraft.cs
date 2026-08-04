namespace TodoList.Core.Tasks;

public static class TaskEditorDraft
{
    public static IReadOnlyList<string> ParseTags(string tagsText)
    {
        return tagsText
            .Split([',', '，'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static IReadOnlyList<SubtaskItem> ParseSubtasks(string subtasksText)
    {
        return subtasksText
            .Split(["\r\n", "\n"], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select((text, index) => new SubtaskItem(Guid.NewGuid(), text, false, index + 1))
            .ToArray();
    }
}
