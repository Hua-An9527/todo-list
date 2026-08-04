namespace TodoList.Core.Notes;

public sealed record Note(
    Guid Id,
    string Title,
    string Body,
    int SortOrder,
    DateTime CreatedAt,
    DateTime UpdatedAt);
