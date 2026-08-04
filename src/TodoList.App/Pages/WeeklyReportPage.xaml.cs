using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TodoList.Core.Layout;
using TodoList.Core.Reports;

namespace TodoList_App.Pages;

public sealed partial class WeeklyReportPage : Page
{
    public WeeklyReportPage()
    {
        InitializeComponent();
        Build();
    }

    private void Build()
    {
        var report = WeeklyReportService.Create(AppData.Tasks, new DateOnly(2026, 7, 27), new DateOnly(2026, 8, 2));
        RootPanel.Children.Clear();
        RootPanel.Children.Add(Header());
        RootPanel.Children.Add(Metrics(report));
        RootPanel.Children.Add(Section("已完成事项", report.CompletedItems));
        RootPanel.Children.Add(Section("待推进事项", report.PendingItems));
        RootPanel.Children.Add(Section("过期未完成", report.OverdueItems));
        RootPanel.Children.Add(Card(new TextBlock { Text = report.GeneratedText, TextWrapping = TextWrapping.Wrap, FontSize = 15 }, "#ffffff"));
    }

    private UIElement Header()
    {
        var grid = new Grid { ColumnSpacing = 12, HorizontalAlignment = HorizontalAlignment.Stretch };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var stack = new StackPanel { Spacing = 4 };
        stack.Children.Add(PageTitleBlock(PageTitleText.FromKey("weekly")));
        stack.Children.Add(new TextBlock { Text = "2026-07-27 ~ 2026-08-02", Foreground = Brush("#667085") });
        stack.Children.Add(new TextBlock { Text = "自动统计任务并生成可复制周报文本。", Foreground = Brush("#667085") });
        grid.Children.Add(stack);
        var copy = new Button { Content = "复制周报文本", Background = Brush("#4f46e5"), Foreground = Brush("#ffffff") };
        Grid.SetColumn(copy, 1);
        grid.Children.Add(copy);
        return grid;
    }

    private UIElement Metrics(WeeklyReport report)
    {
        var grid = new Grid { ColumnSpacing = 10 };
        for (var i = 0; i < 4; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        AddMetric(grid, 0, "总任务", report.TotalTasks.ToString());
        AddMetric(grid, 1, "已完成", report.CompletedTasks.ToString());
        AddMetric(grid, 2, "待处理", report.PendingTasks.ToString());
        AddMetric(grid, 3, "完成率", $"{report.CompletionRate:0.#}%");
        return grid;
    }

    private void AddMetric(Grid grid, int column, string label, string value)
    {
        var stack = new StackPanel { Spacing = 4, HorizontalAlignment = HorizontalAlignment.Center };
        stack.Children.Add(new TextBlock { Text = label, Foreground = Brush("#667085"), HorizontalAlignment = HorizontalAlignment.Center });
        stack.Children.Add(new TextBlock { Text = value, FontSize = 28, FontWeight = Microsoft.UI.Text.FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center });
        var card = Card(stack, "#ffffff");
        Grid.SetColumn(card, column);
        grid.Children.Add(card);
    }

    private UIElement Section(string title, IReadOnlyList<string> items)
    {
        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(new TextBlock { Text = title, Foreground = Brush("#667085"), FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        if (items.Count == 0)
        {
            stack.Children.Add(new TextBlock { Text = "暂无", Foreground = Brush("#8a93a6") });
        }
        else
        {
            foreach (var item in items)
            {
                stack.Children.Add(new TextBlock { Text = "- " + item });
            }
        }

        return Card(stack, "#ffffff");
    }

    private static UIElement PageTitleBlock(PageTitleText text)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Bottom };
        row.Children.Add(new TextBlock { Text = text.Title, FontSize = 26, FontWeight = Microsoft.UI.Text.FontWeights.Bold });
        row.Children.Add(new TextBlock
        {
            Text = text.English,
            Foreground = Brush("#5b5ce2"),
            FontSize = 12,
            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 5)
        });
        return row;
    }

    private static Border Card(UIElement child, string background)
    {
        return new Border
        {
            Padding = new Thickness(14),
            Background = Brush(background),
            BorderBrush = Brush("#e3e7f0"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Child = child
        };
    }

    private static SolidColorBrush Brush(string color)
    {
        return new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, Convert.ToByte(color[1..3], 16), Convert.ToByte(color[3..5], 16), Convert.ToByte(color[5..7], 16)));
    }
}
