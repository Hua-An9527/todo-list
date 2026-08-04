using TodoList.Core.Layout;

namespace TodoList.Core.Tests;

public sealed class PageTitleTextTests
{
    [Theory]
    [InlineData("today", "\u4ECA\u65E5\u5F85\u529E", "TODAY")]
    [InlineData("important", "\u91CD\u8981\u4EFB\u52A1", "IMPORTANT")]
    [InlineData("all", "\u5168\u90E8\u4EFB\u52A1", "ALL TASKS")]
    [InlineData("completed", "\u5DF2\u5B8C\u6210", "COMPLETED")]
    [InlineData("overdue", "\u5DF2\u8FC7\u671F", "OVERDUE")]
    [InlineData("trash", "\u56DE\u6536\u7AD9", "TRASH")]
    [InlineData("notes", "\u4FBF\u7B7E", "NOTES")]
    [InlineData("widgets", "\u684C\u9762\u5C0F\u7EC4\u4EF6", "WIDGETS")]
    [InlineData("weekly", "\u5468\u62A5\u7EDF\u8BA1", "WEEKLY REPORT")]
    [InlineData("settings", "\u8BBE\u7F6E", "SETTINGS")]
    public void MapsKnownPagesToChineseTitleAndEnglishLabel(string key, string title, string english)
    {
        var text = PageTitleText.FromKey(key);

        Assert.Equal(title, text.Title);
        Assert.Equal(english, text.English);
    }
}
