namespace TodoList.Core.Categories;

public sealed record Category(
    Guid Id,
    string Name,
    string Color,
    int SortOrder,
    DateTime CreatedAt,
    DateTime UpdatedAt);
