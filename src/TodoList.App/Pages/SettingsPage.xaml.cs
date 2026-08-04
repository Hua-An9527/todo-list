using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TodoList.Core.Layout;

namespace TodoList_App.Pages;

public sealed partial class SettingsPage : Page
{
    public SettingsPage()
    {
        InitializeComponent();
        Build();
    }

    private void Build()
    {
        RootPanel.Children.Clear();
        RootPanel.Children.Add(PageTitleBlock(PageTitleText.FromKey("settings")));
        RootPanel.Children.Add(new TextBlock { Text = "覆盖启动、通知、备份、外观、桌面小组件和快捷键。", Foreground = Brush("#667085") });

        var grid = new Grid { RowSpacing = 14, ColumnSpacing = 14 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        AddCard(grid, 0, 0, "通用", ["开机自启", "关闭到托盘", "启动时仅托盘"]);
        AddCard(grid, 0, 1, "通知提醒", ["启用 Windows 通知", "稍后提醒 30 分钟", "过期任务继续提醒"]);
        AddCard(grid, 1, 0, "数据与备份", ["每天自动备份", "保留最近 30 天", "导入/导出 SQLite 数据库"]);
        AddCard(grid, 1, 1, "外观", ["跟随系统主题", "紧凑模式", "Fluent UI 8px 圆角"]);
        RootPanel.Children.Add(grid);

        RootPanel.Children.Add(Card(new TextBlock
        {
            Text = $"SQLite 数据库：{AppData.DatabasePath}",
            TextWrapping = TextWrapping.Wrap
        }));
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

    private static void AddCard(Grid grid, int row, int column, string title, IReadOnlyList<string> switches)
    {
        var stack = new StackPanel { Spacing = 10 };
        stack.Children.Add(new TextBlock { Text = title, FontWeight = Microsoft.UI.Text.FontWeights.Bold, FontSize = 18 });
        foreach (var item in switches)
        {
            stack.Children.Add(new ToggleSwitch { Header = item, IsOn = true });
        }

        var card = Card(stack);
        Grid.SetRow(card, row);
        Grid.SetColumn(card, column);
        grid.Children.Add(card);
    }

    private static Border Card(UIElement child)
    {
        return new Border
        {
            Padding = new Thickness(16),
            Background = Brush("#ffffff"),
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
