using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TodoList.Core.Layout;
using TodoList.Core.Notes;

namespace TodoList_App.Pages;

public sealed partial class NotesPage : Page
{
    private const int MaxNotes = 20;
    private const double TileWidth = 136;
    private const double TileHeight = 176;
    private const double ColumnSpacing = 34;
    private const double RowSpacing = 38;
    private const int DesiredColumns = 4;

    private Grid? _boardGrid;

    public NotesPage()
    {
        InitializeComponent();
        Build();
    }

    private void Build()
    {
        RootPanel.Children.Clear();
        RootPanel.Children.Add(Header());
        RootPanel.Children.Add(Board());
    }

    private UIElement Header()
    {
        var grid = new Grid { ColumnSpacing = 12, HorizontalAlignment = HorizontalAlignment.Stretch };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var title = new StackPanel { Spacing = 3 };
        title.Children.Add(PageTitleBlock(PageTitleText.FromKey("notes")));
        title.Children.Add(new TextBlock { Text = $"最多 {MaxNotes} 个便签，适合记录会议纪要、临时想法和周报措辞。", Foreground = Brush("#667085") });
        grid.Children.Add(title);

        var button = new Button { Content = "+ 新建便签", Background = Brush("#4f46e5"), Foreground = Brush("#ffffff") };
        button.Click += async (_, _) => await ShowNoteDialogAsync();
        Grid.SetColumn(button, 1);
        grid.Children.Add(button);
        return grid;
    }

    private UIElement Board()
    {
        _boardGrid = new Grid
        {
            RowSpacing = RowSpacing,
            ColumnSpacing = ColumnSpacing,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        _boardGrid.SizeChanged += (_, args) => RebuildBoard(args.NewSize.Width);
        RebuildBoard(900);
        return _boardGrid;
    }

    private void RebuildBoard(double availableWidth)
    {
        if (_boardGrid is null)
        {
            return;
        }

        _boardGrid.Children.Clear();
        _boardGrid.RowDefinitions.Clear();
        _boardGrid.ColumnDefinitions.Clear();

        var notes = AppData.Notes.OrderBy(note => note.SortOrder).ToArray();
        if (notes.Length == 0)
        {
            _boardGrid.Children.Add(new TextBlock { Text = "暂无便签", Foreground = Brush("#667085") });
            return;
        }

        var columns = ResponsiveGalleryLayout.CalculateColumns(availableWidth, TileWidth, ColumnSpacing, DesiredColumns);
        for (var i = 0; i < columns; i++)
        {
            _boardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        }

        var rows = (int)Math.Ceiling(notes.Length / (double)columns);
        for (var i = 0; i < rows; i++)
        {
            _boardGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        for (var i = 0; i < notes.Length; i++)
        {
            AddTile(_boardGrid, i, columns, notes[i]);
        }
    }

    private void AddTile(Grid grid, int index, int columns, Note note)
    {
        var stack = new StackPanel { Spacing = 10, HorizontalAlignment = HorizontalAlignment.Center };
        var card = new Button
        {
            Width = TileWidth,
            Height = TileHeight,
            Padding = new Thickness(0),
            Background = Brush("#ffffff"),
            BorderBrush = Brush("#101828"),
            BorderThickness = new Thickness(3),
            Content = NotePreview(note)
        };
        card.Click += async (_, _) => await ShowNoteDialogAsync(note);
        var menu = new MenuFlyout();
        var delete = new MenuFlyoutItem { Text = "删除", Icon = new FontIcon { Glyph = "\uE74D" } };
        delete.Click += async (_, _) =>
        {
            await AppData.DeleteNoteAsync(note);
            Build();
        };
        menu.Items.Add(delete);
        card.ContextFlyout = menu;
        stack.Children.Add(card);
        stack.Children.Add(new TextBlock
        {
            Text = note.Title,
            HorizontalAlignment = HorizontalAlignment.Center,
            FontSize = 14,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = TileWidth
        });

        Grid.SetRow(stack, index / columns);
        Grid.SetColumn(stack, index % columns);
        grid.Children.Add(stack);
    }

    private UIElement NotePreview(Note note)
    {
        return new StackPanel
        {
            Padding = new Thickness(10),
            Children =
            {
                new TextBlock { Text = note.Title, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap },
                new TextBlock { Text = note.Body, Foreground = Brush("#667085"), FontSize = 12, TextWrapping = TextWrapping.Wrap, MaxLines = 6 }
            }
        };
    }

    private async Task ShowNoteDialogAsync(Note? note = null)
    {
        if (note is null && AppData.Notes.Count >= MaxNotes)
        {
            await new ContentDialog
            {
                Title = "便签已满",
                Content = $"最多只能创建 {MaxNotes} 个便签。",
                CloseButtonText = "知道了",
                XamlRoot = XamlRoot
            }.ShowAsync();
            return;
        }

        var titleBox = new TextBox { Header = "标题", Text = note?.Title ?? $"便签{AppData.Notes.Count + 1}" };
        var bodyBox = new TextBox { Header = "正文", AcceptsReturn = true, MinHeight = 180, Text = note?.Body ?? "" };
        var content = new StackPanel { Spacing = 12 };
        content.Children.Add(titleBox);
        content.Children.Add(bodyBox);

        var dialog = new ContentDialog
        {
            Title = note is null ? "新建便签" : "编辑便签",
            Content = content,
            PrimaryButtonText = note is null ? "创建便签" : "保存修改",
            CloseButtonText = "取消",
            XamlRoot = XamlRoot
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        var now = DateTime.Now;
        var next = note is null
            ? new Note(Guid.NewGuid(), EmptyTitle(titleBox.Text), bodyBox.Text, AppData.Notes.Count + 1, now, now)
            : note with { Title = EmptyTitle(titleBox.Text), Body = bodyBox.Text, UpdatedAt = now };
        await AppData.SaveNoteAsync(next);
        Build();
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

    private static string EmptyTitle(string title)
    {
        return string.IsNullOrWhiteSpace(title) ? "未命名便签" : title.Trim();
    }

    private static SolidColorBrush Brush(string color)
    {
        return new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(
            255,
            Convert.ToByte(color[1..3], 16),
            Convert.ToByte(color[3..5], 16),
            Convert.ToByte(color[5..7], 16)));
    }
}
