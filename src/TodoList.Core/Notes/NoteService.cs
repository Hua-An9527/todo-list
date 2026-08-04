namespace TodoList.Core.Notes;

public static class NoteService
{
    public const int MaxNotes = 20;

    public static NoteLimitResult CanAddNote(IReadOnlyCollection<Note> existingNotes)
    {
        return existingNotes.Count >= MaxNotes
            ? new NoteLimitResult(false, "便签最多只能创建 20 个。")
            : new NoteLimitResult(true, "可以创建便签。");
    }
}
