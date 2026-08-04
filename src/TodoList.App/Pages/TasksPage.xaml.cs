using System.Collections.Specialized;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using TodoList.Core.Categories;
using TodoList.Core.Layout;
using TodoList.Core.Tasks;
using Windows.UI.Text;

namespace TodoList_App.Pages;

public sealed partial class TasksPage : Page
{
    private string _mode = "today";
    private bool _showGantt;
    private Guid? _categoryId;

    public TasksPage()
    {
        InitializeComponent();
        Loaded += TasksPage_Loaded;
        Unloaded += TasksPage_Unloaded;
    }

    private void TasksPage_Loaded(object sender, RoutedEventArgs e)
    {
        AppData.SearchChanged += Refresh;
        AppData.Tasks.CollectionChanged += Tasks_CollectionChanged;
        AppData.Categories.CollectionChanged += Categories_CollectionChanged;
    }

    private void TasksPage_Unloaded(object sender, RoutedEventArgs e)
    {
        AppData.SearchChanged -= Refresh;
        AppData.Tasks.CollectionChanged -= Tasks_CollectionChanged;
        AppData.Categories.CollectionChanged -= Categories_CollectionChanged;
    }

    private void Tasks_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Build();
    }

    private void Categories_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Build();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        if (e.Parameter is CategoryNavigationParameter categoryParameter)
        {
            _mode = "category";
            _categoryId = categoryParameter.CategoryId;
        }
        else
        {
            _mode = e.Parameter as string ?? "today";
            _categoryId = null;
        }

        Build();
    }

    public async Task ShowTaskDialogAsync(TodoTask? task = null)
    {
        var now = DateTime.Now;
        var titleBox = new TextBox { Header = "任务标题", PlaceholderText = "输入任务标题", Text = task?.Title ?? "" };
        var descriptionBox = new TextBox { Header = "任务描述", AcceptsReturn = true, MinHeight = 72, Text = task?.Description ?? "" };
        var priorityBox = Combo("优先级", ["P1 重要任务", "P2 中优先级", "P3 低优先级"], PriorityText(task?.Priority ?? TaskPriority.P2));
        var defaultCategoryId = task is null
            ? (_mode == "category" ? _categoryId : AppData.FindWorkCategoryId())
            : task.CategoryId;
        var categoryBox = CategoryCombo(defaultCategoryId);
        var typeBox = Combo("任务类型", ["独立任务", "每日重复", "每周重复", "每月重复"], TypeText(task?.Type ?? TodoTaskType.OneTime));
        var startBox = new TextBox { Header = "开始时间", Text = FormatDateTime(task?.StartAt ?? now) };
        var dueBox = new TextBox { Header = "截止时间", Text = FormatDateTime(task?.DueAt ?? now.Date.AddHours(17).AddMinutes(30)) };
        var hoursBox = new TextBox { Header = "预计工时", Text = (task?.EstimatedHours ?? 0).ToString("0.##") };
        var reminderBox = new TextBox { Header = "提醒时间", Text = FormatDateTime(task?.ReminderAt ?? now.Date.AddHours(17)) };
        var subtasksBox = new TextBox
        {
            Header = "子任务",
            PlaceholderText = "每行一个子任务",
            AcceptsReturn = true,
            MinHeight = 86,
            Text = task is null ? "" : string.Join(Environment.NewLine, task.Subtasks.OrderBy(item => item.SortOrder).Select(item => item.Text))
        };
        var tagsBox = new TextBox { Header = "标签", PlaceholderText = "多个标签用逗号分隔", Text = task is null ? "" : string.Join(", ", task.Tags) };

        var grid = new Grid { ColumnSpacing = 12, RowSpacing = 12 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        AddFullRow(grid, titleBox, 0);
        AddFullRow(grid, descriptionBox, 1);
        AddField(grid, priorityBox, 2, 0);
        AddField(grid, categoryBox, 2, 1);
        AddField(grid, typeBox, 2, 2);
        AddField(grid, startBox, 3, 0);
        AddField(grid, dueBox, 3, 1);
        AddField(grid, hoursBox, 3, 2);
        AddFullRow(grid, reminderBox, 4);
        AddFullRow(grid, subtasksBox, 5);
        AddFullRow(grid, tagsBox, 6);

        var dialog = new ContentDialog
        {
            Title = task is null ? "新建任务" : "编辑任务",
            Content = grid,
            PrimaryButtonText = task is null ? "创建任务" : "保存修改",
            CloseButtonText = "取消",
            XamlRoot = XamlRoot,
            MaxWidth = 760
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        var startAt = ParseDateTimeOrDefault(startBox.Text, task?.StartAt ?? now);
        var dueAt = ParseDateTimeOrDefault(dueBox.Text, task?.DueAt ?? now.Date.AddHours(17).AddMinutes(30));
        var reminderAt = ParseDateTimeOrDefault(reminderBox.Text, task?.ReminderAt ?? now.Date.AddHours(17));
        var priority = ParsePriority((string)priorityBox.SelectedItem);
        var type = ParseType((string)typeBox.SelectedItem);
        var categoryId = (categoryBox.SelectedItem as CategoryOption)?.Id;
        var tags = TaskEditorDraft.ParseTags(tagsBox.Text);
        var subtasks = TaskEditorDraft.ParseSubtasks(subtasksBox.Text);
        var estimatedHours = double.TryParse(hoursBox.Text, out var parsedHours) ? parsedHours : 0;
        var timestamp = DateTime.Now;

        var next = task is null
            ? new TodoTask(Guid.NewGuid(), Guid.NewGuid(), EmptyTitle(titleBox.Text), descriptionBox.Text.Trim(), priority, categoryId, tags, type, TodoTaskStatus.Pending, null, startAt, dueAt, reminderAt, estimatedHours, subtasks, timestamp, timestamp, null, null)
            : task with
            {
                Title = EmptyTitle(titleBox.Text),
                Description = descriptionBox.Text.Trim(),
                Priority = priority,
                CategoryId = categoryId,
                Tags = tags,
                Type = type,
                StartAt = startAt,
                DueAt = dueAt,
                ReminderAt = reminderAt,
                EstimatedHours = estimatedHours,
                Subtasks = subtasks,
                UpdatedAt = timestamp
            };

        await AppData.SaveTaskAsync(next);
        Build();
    }

    private void Build()
    {
        RootPanel.Children.Clear();
        RootPanel.Children.Add(Header());
        RootPanel.Children.Add(_mode != "completed" && _showGantt ? GanttView() : TaskListView());
    }

    private void Refresh()
    {
        Build();
    }

    private UIElement Header()
    {
        var grid = new Grid { ColumnSpacing = 12, HorizontalAlignment = HorizontalAlignment.Stretch };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var titleStack = new StackPanel { Spacing = 2 };
        var category = _mode == "category" ? AppData.FindCategory(_categoryId) : null;
        var pageTitle = category is null
            ? PageTitleText.FromKey(_mode)
            : new PageTitleText(category.Name, "CATEGORY");
        titleStack.Children.Add(PageTitleBlock(pageTitle, category?.Color));
        titleStack.Children.Add(new TextBlock { Text = $"{VisibleTasks().Count} 个任务", Foreground = Brush("#667085"), FontSize = 12 });
        grid.Children.Add(titleStack);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Right };
        if (_mode != "completed")
        {
            var viewButton = new Button { Content = _showGantt ? "列表" : "甘特图" };
            viewButton.Click += (_, _) =>
            {
                _showGantt = !_showGantt;
                Build();
            };
            actions.Children.Add(viewButton);
        }

        var newButton = new Button { Content = "+ 新建任务", Background = Brush("#4f46e5"), Foreground = Brush("#ffffff") };
        newButton.Click += async (_, _) => await ShowTaskDialogAsync();
        actions.Children.Add(newButton);
        Grid.SetColumn(actions, 1);
        grid.Children.Add(actions);
        return grid;
    }

    private UIElement TaskListView()
    {
        var stack = new StackPanel { Spacing = 8, HorizontalAlignment = HorizontalAlignment.Stretch };
        var tasks = VisibleTasks();
        if (tasks.Count == 0)
        {
            stack.Children.Add(new TextBlock { Text = "没有匹配的任务", Foreground = Brush("#667085") });
            return stack;
        }

        foreach (var group in tasks.GroupBy(task => task.Status))
        {
            stack.Children.Add(new TextBlock { Text = $"{StatusText(group.Key)}  {group.Count()}", Foreground = Brush("#667085"), FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 0) });
            foreach (var task in group)
            {
                stack.Children.Add(TaskRow(task));
            }
        }

        return stack;
    }

    private UIElement TaskRow(TodoTask task)
    {
        var grid = new Grid { ColumnSpacing = 8, Padding = new Thickness(10, 8, 10, 8), HorizontalAlignment = HorizontalAlignment.Stretch };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var checkbox = new CheckBox { IsChecked = task.IsCompleted, VerticalAlignment = VerticalAlignment.Center };
        checkbox.Click += async (_, _) =>
        {
            await AppData.ToggleCompleteAsync(task);
            Build();
        };
        grid.Children.Add(checkbox);

        var body = new StackPanel { Spacing = 3 };
        var title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        var titleText = new TextBlock
        {
            Text = task.Title,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            FontSize = 14,
            TextDecorations = task.IsCompleted
                ? TextDecorations.Strikethrough
                : TextDecorations.None
        };
        title.Children.Add(titleText);
        title.Children.Add(Chip(task.Priority.ToString(), PriorityColor(task.Priority)));
        body.Children.Add(title);
        body.Children.Add(new TextBlock
        {
            Text = $"{ResolveCategoryName(task)}  截止 {task.DueAt:yyyy/MM/dd HH:mm}  {task.EstimatedHours:0.##}h  {string.Join(" ", task.Tags.Select(tag => $"#{tag}"))}",
            Foreground = Brush("#7a8497"),
            FontSize = 12,
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        Grid.SetColumn(body, 1);
        grid.Children.Add(body);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        var edit = IconButton("\uE70F", "编辑任务");
        edit.Click += async (_, _) => await ShowTaskDialogAsync(task);
        actions.Children.Add(edit);
        var delete = IconButton("\uE74D", "删除到回收站");
        delete.Click += async (_, _) =>
        {
            await AppData.MoveToTrashAsync(task);
            Build();
        };
        actions.Children.Add(delete);
        Grid.SetColumn(actions, 2);
        grid.Children.Add(actions);

        return Card(grid, "#ffffff");
    }

    private UIElement GanttView()
    {
        var stack = new StackPanel { Spacing = 8, HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var task in VisibleTasks())
        {
            var grid = new Grid { ColumnSpacing = 10, Padding = new Thickness(10), HorizontalAlignment = HorizontalAlignment.Stretch };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.Children.Add(new TextBlock { Text = $"{task.Title}\n{ResolveCategoryName(task)} - {task.Priority}", TextWrapping = TextWrapping.Wrap });
            var bar = new Border
            {
                Background = Brush(PriorityColor(task.Priority)),
                CornerRadius = new CornerRadius(6),
                Height = 24,
                Child = new TextBlock { Text = task.DueAt.ToString("MM/dd HH:mm"), Foreground = Brush("#ffffff"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            Grid.SetColumn(bar, 1);
            grid.Children.Add(bar);
            stack.Children.Add(Card(grid, "#ffffff"));
        }

        return stack;
    }

    private IReadOnlyList<TodoTask> VisibleTasks()
    {
        IEnumerable<TodoTask> tasks = _mode switch
        {
            "today" => TaskQueryService.GetTodayTasks(AppData.Tasks, DateOnly.FromDateTime(DateTime.Now)),
            "important" => TaskQueryService.GetImportantTasks(AppData.Tasks),
            "completed" => AppData.Tasks.Where(task => task.Status == TodoTaskStatus.Completed),
            "overdue" => AppData.Tasks.Where(task => task.Status == TodoTaskStatus.Overdue),
            "trash" => AppData.Tasks.Where(task => task.Status == TodoTaskStatus.Trash),
            "category" when _categoryId is Guid categoryId => TaskQueryService.GetCategoryTasks(AppData.Tasks, categoryId),
            _ => TaskQueryService.GetVisibleTasks(AppData.Tasks)
        };

        if (!string.IsNullOrWhiteSpace(AppData.SearchQuery))
        {
            tasks = tasks.Where(task => Matches(task, AppData.SearchQuery));
        }

        return tasks.OrderBy(task => task.DueAt).ThenBy(task => task.Priority).ToArray();
    }

    private static UIElement PageTitleBlock(PageTitleText text, string? accentColor = null)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Bottom };
        row.Children.Add(new TextBlock { Text = text.Title, FontSize = 24, FontWeight = Microsoft.UI.Text.FontWeights.Bold });
        row.Children.Add(new TextBlock
        {
            Text = text.English,
            Foreground = Brush(accentColor ?? "#5b5ce2"),
            FontSize = 12,
            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 4)
        });
        return row;
    }

    private static string StatusText(TodoTaskStatus status) => status switch
    {
        TodoTaskStatus.Pending => "待处理",
        TodoTaskStatus.Completed => "已完成",
        TodoTaskStatus.Overdue => "已过期",
        TodoTaskStatus.Trash => "回收站",
        _ => status.ToString()
    };

    private static Button IconButton(string glyph, string tooltip)
    {
        var button = new Button
        {
            Content = new FontIcon { Glyph = glyph, FontSize = 14 },
            Width = 32,
            Height = 32,
            MinWidth = 32,
            MinHeight = 32,
            Padding = new Thickness(0)
        };
        ToolTipService.SetToolTip(button, tooltip);
        return button;
    }

    private static ComboBox Combo(string header, string[] values, string selected)
    {
        var box = new ComboBox { Header = header, HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var value in values)
        {
            box.Items.Add(value);
        }

        box.SelectedItem = values.Contains(selected) ? selected : values[0];
        return box;
    }

    private static ComboBox CategoryCombo(Guid? selectedCategoryId)
    {
        var box = new ComboBox { Header = "分类", HorizontalAlignment = HorizontalAlignment.Stretch };
        var options = new List<CategoryOption> { new(null, "无分类") };
        options.AddRange(AppData.Categories
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.CreatedAt)
            .Select(category => new CategoryOption(category.Id, category.Name)));
        foreach (var option in options)
        {
            box.Items.Add(option);
        }

        box.SelectedItem = options.FirstOrDefault(option => option.Id == selectedCategoryId) ?? options[0];
        return box;
    }

    private static void AddField(Grid grid, FrameworkElement element, int row, int column)
    {
        while (grid.RowDefinitions.Count <= row)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        Grid.SetRow(element, row);
        Grid.SetColumn(element, column);
        grid.Children.Add(element);
    }

    private static void AddFullRow(Grid grid, FrameworkElement element, int row)
    {
        AddField(grid, element, row, 0);
        Grid.SetColumnSpan(element, 3);
    }

    private static string FormatDateTime(DateTime value)
    {
        return value.ToString("yyyy/MM/dd HH:mm");
    }

    private static DateTime ParseDateTimeOrDefault(string value, DateTime fallback)
    {
        return DateTime.TryParse(value, out var parsed) ? parsed : fallback;
    }

    private static string PriorityText(TaskPriority priority) => priority switch
    {
        TaskPriority.P1 => "P1 重要任务",
        TaskPriority.P3 => "P3 低优先级",
        _ => "P2 中优先级"
    };

    private static TaskPriority ParsePriority(string value)
    {
        return value.StartsWith("P1", StringComparison.Ordinal) ? TaskPriority.P1 :
            value.StartsWith("P3", StringComparison.Ordinal) ? TaskPriority.P3 :
            TaskPriority.P2;
    }

    private static string TypeText(TodoTaskType type) => type switch
    {
        TodoTaskType.Daily => "每日重复",
        TodoTaskType.Weekly => "每周重复",
        TodoTaskType.Monthly => "每月重复",
        _ => "独立任务"
    };

    private static TodoTaskType ParseType(string value)
    {
        return value switch
        {
            "每日重复" => TodoTaskType.Daily,
            "每周重复" => TodoTaskType.Weekly,
            "每月重复" => TodoTaskType.Monthly,
            _ => TodoTaskType.OneTime
        };
    }

    private static string EmptyTitle(string title)
    {
        return string.IsNullOrWhiteSpace(title) ? "未命名任务" : title.Trim();
    }

    private static bool Matches(TodoTask task, string query)
    {
        var categoryName = AppData.FindCategory(task.CategoryId)?.Name ?? "无分类";
        return Contains(task.Title, query) ||
               Contains(task.Description, query) ||
               Contains(categoryName, query) ||
               task.Tags.Any(tag => Contains(tag, query));
    }

    private static string ResolveCategoryName(TodoTask task)
    {
        return AppData.FindCategory(task.CategoryId)?.Name ?? "无分类";
    }

    private static bool Contains(string value, string query)
    {
        return value.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private static string PriorityColor(TaskPriority priority) => priority switch
    {
        TaskPriority.P1 => "#e11d48",
        TaskPriority.P2 => "#ea580c",
        _ => "#16a34a"
    };

    private static Border Card(UIElement child, string background)
    {
        return new Border
        {
            Background = Brush(background),
            BorderBrush = Brush("#e3e7f0"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Child = child
        };
    }

    private static Border Chip(string text, string background, string foreground = "#ffffff")
    {
        return new Border
        {
            Background = Brush(background),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(6, 1, 6, 1),
            Child = new TextBlock { Text = text, Foreground = Brush(foreground), FontSize = 11, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold }
        };
    }

    private static SolidColorBrush Brush(string color)
    {
        return new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(
            255,
            Convert.ToByte(color[1..3], 16),
            Convert.ToByte(color[3..5], 16),
            Convert.ToByte(color[5..7], 16)));
    }

    private sealed record CategoryOption(Guid? Id, string Name)
    {
        public override string ToString() => Name;
    }
}
