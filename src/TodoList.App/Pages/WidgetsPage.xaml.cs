using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TodoList.Core.Layout;

namespace TodoList_App.Pages;

public sealed partial class WidgetsPage : Page
{
    public WidgetsPage()
    {
        InitializeComponent();
        Build();
    }

    private void Build()
    {
        RootPanel.Children.Clear();
        RootPanel.Children.Add(PageTitleBlock(PageTitleText.FromKey("widgets")));
        RootPanel.Children.Add(new TextBlock { Text = "托盘菜单中的“显示/隐藏小组件”会打开 Todo 小组件和便签小组件。两个窗口可拖动、可置顶、关闭时隐藏。", Foreground = Brush("#667085"), TextWrapping = TextWrapping.Wrap });

        var grid = new Grid { ColumnSpacing = 18, MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var todo = WidgetCard("Todo 小组件", ["显示今日任务", "勾选完成任务", "快速新建任务"]);
        var note = WidgetCard("便签小组件", ["显示当前便签", "左右箭头切换便签", "内容随便签页数据更新"]);
        Grid.SetColumn(note, 1);
        grid.Children.Add(todo);
        grid.Children.Add(note);
        RootPanel.Children.Add(grid);
    }

    private static UIElement PageTitleBlock(PageTitleText text)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Bottom };
        row.Children.Add(new TextBlock { Text = text.Title, FontSize = 28, FontWeight = Microsoft.UI.Text.FontWeights.Bold });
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

    private static Border WidgetCard(string title, IReadOnlyList<string> lines)
    {
        var stack = new StackPanel { Spacing = 10 };
        stack.Children.Add(new TextBlock { Text = title, FontWeight = Microsoft.UI.Text.FontWeights.Bold, FontSize = 18 });
        foreach (var line in lines)
        {
            stack.Children.Add(new TextBlock { Text = "- " + line, Foreground = Brush("#475467") });
        }

        return new Border
        {
            Padding = new Thickness(16),
            MinHeight = 160,
            Background = Brush("#ffffff"),
            BorderBrush = Brush("#d5dbea"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Child = stack
        };
    }

    private static SolidColorBrush Brush(string color)
    {
        return new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, Convert.ToByte(color[1..3], 16), Convert.ToByte(color[3..5], 16), Convert.ToByte(color[5..7], 16)));
    }
}
