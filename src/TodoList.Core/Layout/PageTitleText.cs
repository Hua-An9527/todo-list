namespace TodoList.Core.Layout;

public sealed record PageTitleText(string Title, string English)
{
    public static PageTitleText FromKey(string key)
    {
        return key switch
        {
            "important" => new PageTitleText("\u91CD\u8981\u4EFB\u52A1", "IMPORTANT"),
            "all" => new PageTitleText("\u5168\u90E8\u4EFB\u52A1", "ALL TASKS"),
            "completed" => new PageTitleText("\u5DF2\u5B8C\u6210", "COMPLETED"),
            "overdue" => new PageTitleText("\u5DF2\u8FC7\u671F", "OVERDUE"),
            "trash" => new PageTitleText("\u56DE\u6536\u7AD9", "TRASH"),
            "notes" => new PageTitleText("\u4FBF\u7B7E", "NOTES"),
            "widgets" => new PageTitleText("\u684C\u9762\u5C0F\u7EC4\u4EF6", "WIDGETS"),
            "weekly" => new PageTitleText("\u5468\u62A5\u7EDF\u8BA1", "WEEKLY REPORT"),
            "settings" => new PageTitleText("\u8BBE\u7F6E", "SETTINGS"),
            _ => new PageTitleText("\u4ECA\u65E5\u5F85\u529E", "TODAY")
        };
    }
}
