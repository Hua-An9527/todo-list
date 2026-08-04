namespace TodoList.Core.Reports;

public sealed record WeeklyReport(
    DateOnly StartDate,
    DateOnly EndDate,
    int TotalTasks,
    int CompletedTasks,
    int PendingTasks,
    int OverdueTasks,
    double CompletionRate,
    IReadOnlyList<string> CompletedItems,
    IReadOnlyList<string> PendingItems,
    IReadOnlyList<string> OverdueItems,
    string GeneratedText);
