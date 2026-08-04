using System.Collections.Specialized;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using TodoList.Core.Notes;
using TodoList.Core.Tasks;
using TodoList.Core.Widgets;
using TodoList_App.Services;
using Windows.Graphics;
using Windows.System;

namespace TodoList_App.Widgets;

public sealed class DesktopWidgetWindow : Window
{
    private readonly WidgetKind _kind;
    private readonly Grid _root = new() { Background = Brush("#f8fafc") };
    private readonly Grid _titleBar = new() { Padding = new Thickness(12, 7, 12, 7), Background = Brush("#eef2ff") };
    private readonly Grid _dragRegion = new();
    private readonly StackPanel _contentPanel = new() { Spacing = 10 };
    private readonly Image _layerImage = new()
    {
        Source = new SvgImageSource(new Uri("ms-appx:///Assets/gis-layer.svg")),
        Width = 16,
        Height = 16,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        RenderTransformOrigin = new Windows.Foundation.Point(0.5, 0.5),
        RenderTransform = new RotateTransform()
    };
    private readonly Button _layerButton = new() { Width = 28, Height = 28, MinWidth = 28, MinHeight = 28, Padding = new Thickness(0) };
    private readonly Button _lockButton = new() { Width = 28, Height = 28, MinWidth = 28, MinHeight = 28, Padding = new Thickness(0) };
    private readonly TextBox _quickAddBox = new() { PlaceholderText = "\u8F93\u5165\u4EFB\u52A1\u6807\u9898\uFF0C\u6309 Enter \u521B\u5EFA" };
    private bool _allowClose;
    private int _noteIndex;
    private WidgetState _state;
    private readonly WidgetDragRegionController _dragRegionController;

    public DesktopWidgetWindow(WidgetKind kind)
    {
        _kind = kind;
        _state = WidgetState.Default(WidgetKey, DefaultLeft, 80, DefaultWidth, DefaultHeight);
        _layerButton.Content = _layerImage;
        _layerButton.Click += (_, _) => ToggleLayerMode();

        Title = kind == WidgetKind.TodayTasks ? "Todo \u5C0F\u7EC4\u4EF6" : "\u4FBF\u7B7E\u5C0F\u7EC4\u4EF6";
        ExtendsContentIntoTitleBar = true;
        Content = BuildContent();
        ConfigureWindowChrome();
        _dragRegionController = new WidgetDragRegionController(AppWindow, _dragRegion);
        AppWindow.Resize(new SizeInt32(_state.Width, _state.Height));
        AppWindow.Move(new PointInt32(_state.Left, _state.Top));
        AppWindow.Closing += AppWindow_Closing;
        AppData.Tasks.CollectionChanged += Tasks_CollectionChanged;

        _ = LoadStateAsync();
        Refresh();
    }

    private string WidgetKey => _kind == WidgetKind.TodayTasks ? "today_tasks" : "notes";

    private int DefaultLeft => _kind == WidgetKind.TodayTasks ? 80 : 430;

    private int DefaultWidth => _kind == WidgetKind.TodayTasks ? 340 : 300;

    private int DefaultHeight => _kind == WidgetKind.TodayTasks ? 420 : 330;

    public void ShowWidget()
    {
        Refresh();
        WindowVisibilityService.Show(this);
        NativeWindowService.HideFromTaskbar(this);
        ApplyLayerMode();
    }

    public void HideWidget()
    {
        _ = SaveStateAsync();
        WindowVisibilityService.Hide(this);
    }

    public void CloseWidget()
    {
        _allowClose = true;
        _ = SaveStateAsync();
        Close();
    }

    private UIElement BuildContent()
    {
        _root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(42) });
        _root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        _titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _dragRegion.Children.Add(new TextBlock
        {
            Text = Title,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        });
        _titleBar.Children.Add(_dragRegion);
        Grid.SetColumn(_layerButton, 1);
        _titleBar.Children.Add(_layerButton);
        _lockButton.Content = new FontIcon { Glyph = "\uE72E", FontSize = 13 };
        _lockButton.Click += (_, _) => ToggleLock();
        ToolTipService.SetToolTip(_lockButton, "\u9501\u5B9A\u4F4D\u7F6E");
        Grid.SetColumn(_lockButton, 2);
        _titleBar.Children.Add(_lockButton);

        var closeButton = new Button
        {
            Content = new FontIcon { Glyph = "\uE8BB", FontSize = 12 },
            Width = 28,
            Height = 28,
            MinWidth = 28,
            MinHeight = 28,
            Padding = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Center
        };
        closeButton.Click += (_, _) => HideWidget();
        ToolTipService.SetToolTip(closeButton, "\u5173\u95ED\u5C0F\u7EC4\u4EF6");
        Grid.SetColumn(closeButton, 3);
        _titleBar.Children.Add(closeButton);
        _root.Children.Add(_titleBar);

        if (_kind == WidgetKind.TodayTasks)
        {
            var todoContent = new Grid { Padding = new Thickness(12), RowSpacing = 10 };
            todoContent.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            todoContent.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            _quickAddBox.KeyDown += QuickAddBox_KeyDown;
            todoContent.Children.Add(_quickAddBox);

            var scrollViewer = new ScrollViewer { Content = _contentPanel };
            Grid.SetRow(scrollViewer, 1);
            todoContent.Children.Add(scrollViewer);
            Grid.SetRow(todoContent, 1);
            _root.Children.Add(todoContent);
        }
        else
        {
            var scrollViewer = new ScrollViewer { Content = _contentPanel };
            var padded = new Border { Padding = new Thickness(12), Child = scrollViewer };
            Grid.SetRow(padded, 1);
            _root.Children.Add(padded);
        }

        return _root;
    }

    private void ConfigureWindowChrome()
    {
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = true;
            presenter.IsAlwaysOnTop = true;
            try
            {
                presenter.SetBorderAndTitleBar(true, false);
            }
            catch
            {
                // Older Windows App SDK runtimes may not expose border/titlebar mutation.
            }
        }

        NativeWindowService.HideFromTaskbar(this);
    }

    private async Task LoadStateAsync()
    {
        try
        {
            _state = await AppData.WidgetStateRepository.GetAsync(WidgetKey)
                ?? WidgetState.Default(WidgetKey, DefaultLeft, 80, DefaultWidth, DefaultHeight);
            AppWindow.Move(new PointInt32(_state.Left, _state.Top));
            AppWindow.Resize(new SizeInt32(_state.Width, _state.Height));
            UpdateLayerButtonVisual();
            ApplyLock();
            ApplyLayerMode();
        }
        catch (Exception ex)
        {
            App.WriteCrashLog(ex);
        }
    }

    private async Task SaveStateAsync()
    {
        try
        {
            var position = AppWindow.Position;
            var size = AppWindow.Size;
            _state = _state with
            {
                LayerMode = _state.LayerMode,
                IsPositionLocked = _state.IsPositionLocked,
                Left = position.X,
                Top = position.Y,
                Width = size.Width,
                Height = size.Height,
                UpdatedAt = DateTime.UtcNow
            };
            await AppData.WidgetStateRepository.SaveAsync(_state);
        }
        catch (Exception ex)
        {
            App.WriteCrashLog(ex);
        }
    }

    private void ToggleLock()
    {
        _state = _state with { IsPositionLocked = !_state.IsPositionLocked };
        ApplyLock();
        _ = SaveStateAsync();
    }

    private void ApplyLock()
    {
        _lockButton.Content = new FontIcon { Glyph = _state.IsPositionLocked ? "\uE785" : "\uE72E", FontSize = 13 };
        ToolTipService.SetToolTip(_lockButton, _state.IsPositionLocked ? "\u89E3\u9501\u4F4D\u7F6E" : "\u9501\u5B9A\u4F4D\u7F6E");
        _dragRegionController.SetLocked(_state.IsPositionLocked);
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = !_state.IsPositionLocked;
        }
    }

    private void ApplyLayerMode()
    {
        if (_state.LayerMode == WidgetLayerMode.TopMost)
        {
            NativeWindowService.SetTopMost(this, true);
        }
        else
        {
            NativeWindowService.SendToDesktopLayer(this);
        }
    }

    private void ToggleLayerMode()
    {
        _state = _state with
        {
            LayerMode = _state.LayerMode == WidgetLayerMode.TopMost
                ? WidgetLayerMode.Desktop
                : WidgetLayerMode.TopMost
        };
        ApplyLayerMode();
        UpdateLayerButtonVisual();
        _ = SaveStateAsync();
    }

    private void UpdateLayerButtonVisual()
    {
        ((RotateTransform)_layerImage.RenderTransform).Angle = _state.LayerMode == WidgetLayerMode.TopMost ? 0 : 180;
        ToolTipService.SetToolTip(
            _layerButton,
            _state.LayerMode == WidgetLayerMode.TopMost
                ? "\u5F53\u524D\u7F6E\u4E8E\u6240\u6709\u5E94\u7528\u9876\u5C42\uFF0C\u70B9\u51FB\u7F6E\u4E8E\u684C\u9762"
                : "\u5F53\u524D\u7F6E\u4E8E\u684C\u9762\uFF0C\u70B9\u51FB\u7F6E\u9876");
    }

    private void Refresh()
    {
        _contentPanel.Children.Clear();
        if (_kind == WidgetKind.TodayTasks)
        {
            AddTodayTasks();
        }
        else
        {
            AddNote();
        }
    }

    private void AddTodayTasks()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var tasks = TaskQueryService.GetTodayTasks(AppData.Tasks, today)
            .Where(task => !task.IsCompleted)
            .Take(8)
            .ToArray();

        if (tasks.Length == 0)
        {
            _contentPanel.Children.Add(new TextBlock { Text = "\u4ECA\u65E5\u6CA1\u6709\u5F85\u529E\u4EFB\u52A1", Foreground = Brush("#667085") });
            return;
        }

        foreach (var task in tasks)
        {
            _contentPanel.Children.Add(TaskRow(task));
        }
    }

    private UIElement TaskRow(TodoTask task)
    {
        var grid = new Grid { ColumnSpacing = 0, Padding = new Thickness(8), HorizontalAlignment = HorizontalAlignment.Stretch };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var check = new CheckBox
        {
            IsChecked = false,
            MinWidth = 0,
            Padding = new Thickness(0),
            Margin = new Thickness(0, 0, 4, 0),
            VerticalAlignment = VerticalAlignment.Top
        };
        check.Click += async (_, _) =>
        {
            await AppData.ToggleCompleteAsync(task);
            Refresh();
        };
        grid.Children.Add(check);

        var body = new StackPanel { Spacing = 2 };
        body.Children.Add(new TextBlock
        {
            Text = task.Title,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = Brush(task.Priority == TaskPriority.P1 ? "#e11d48" : "#344054"),
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        body.Children.Add(new TextBlock
        {
            Text = $"{task.Priority}  {task.DueAt:HH:mm}  {task.EstimatedHours:0.##}h",
            Foreground = Brush("#7a8497"),
            FontSize = 12
        });
        Grid.SetColumn(body, 1);
        grid.Children.Add(body);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        var edit = IconButton("\uE70F", "\u7F16\u8F91\u4EFB\u52A1");
        edit.Click += async (_, _) => await EditTaskAsync(task);
        actions.Children.Add(edit);
        var delete = IconButton("\uE74D", "\u5220\u9664\u5230\u56DE\u6536\u7AD9");
        delete.Click += async (_, _) =>
        {
            await AppData.MoveToTrashAsync(task);
            Refresh();
        };
        actions.Children.Add(delete);
        Grid.SetColumn(actions, 2);
        grid.Children.Add(actions);

        return new Border
        {
            Background = Brush("#ffffff"),
            BorderBrush = Brush("#e3e7f0"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Child = grid
        };
    }

    private void Tasks_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_kind == WidgetKind.TodayTasks)
        {
            Refresh();
        }
    }

    private async void QuickAddBox_KeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key != VirtualKey.Enter || string.IsNullOrWhiteSpace(_quickAddBox.Text))
        {
            return;
        }

        args.Handled = true;
        await AppData.CreateQuickTaskAsync(_quickAddBox.Text);
        _quickAddBox.Text = "";
        Refresh();
    }

    private async Task EditTaskAsync(TodoTask task)
    {
        var titleBox = new TextBox { Header = "\u4EFB\u52A1\u6807\u9898", Text = task.Title };
        var descriptionBox = new TextBox { Header = "\u4EFB\u52A1\u63CF\u8FF0", Text = task.Description, AcceptsReturn = true, MinHeight = 72 };
        var stack = new StackPanel { Spacing = 10 };
        stack.Children.Add(titleBox);
        stack.Children.Add(descriptionBox);

        var dialog = new ContentDialog
        {
            Title = "\u7F16\u8F91\u4EFB\u52A1",
            Content = stack,
            PrimaryButtonText = "\u4FDD\u5B58",
            CloseButtonText = "\u53D6\u6D88",
            XamlRoot = _root.XamlRoot
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        await AppData.SaveTaskAsync(task with
        {
            Title = string.IsNullOrWhiteSpace(titleBox.Text) ? task.Title : titleBox.Text.Trim(),
            Description = descriptionBox.Text.Trim(),
            UpdatedAt = DateTime.Now
        });
        Refresh();
    }

    private void AddNote()
    {
        var notes = AppData.Notes.OrderBy(item => item.SortOrder).ToArray();
        if (notes.Length == 0)
        {
            _contentPanel.Children.Add(new TextBlock { Text = "\u6682\u65E0\u4FBF\u7B7E", Foreground = Brush("#667085") });
            return;
        }

        _noteIndex = Math.Clamp(_noteIndex, 0, notes.Length - 1);
        var note = notes[_noteIndex];
        _contentPanel.Children.Add(NoteHeader(note, notes.Length));
        _contentPanel.Children.Add(new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(note.Body) ? "\u4FBF\u7B7E\u5185\u5BB9\u4E3A\u7A7A" : note.Body,
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brush("#475467")
        });
    }

    private UIElement NoteHeader(Note note, int count)
    {
        var grid = new Grid { ColumnSpacing = 8 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var previous = IconButton("\uE72B", "\u4E0A\u4E00\u5F20\u4FBF\u7B7E");
        previous.Click += (_, _) =>
        {
            _noteIndex = (_noteIndex - 1 + count) % count;
            Refresh();
        };
        grid.Children.Add(previous);

        var title = new TextBlock
        {
            Text = note.Title,
            FontSize = 18,
            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        Grid.SetColumn(title, 1);
        grid.Children.Add(title);

        var next = IconButton("\uE72A", "\u4E0B\u4E00\u5F20\u4FBF\u7B7E");
        next.Click += (_, _) =>
        {
            _noteIndex = (_noteIndex + 1) % count;
            Refresh();
        };
        Grid.SetColumn(next, 2);
        grid.Children.Add(next);

        return grid;
    }

    private void AppWindow_Closing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        _ = SaveStateAsync();
        if (_allowClose || App.IsExitRequested)
        {
            AppData.Tasks.CollectionChanged -= Tasks_CollectionChanged;
            return;
        }

        args.Cancel = true;
        HideWidget();
    }

    private static Button IconButton(string glyph, string tooltip)
    {
        var button = new Button
        {
            Content = new FontIcon { Glyph = glyph, FontSize = 13 },
            Width = 28,
            Height = 28,
            MinWidth = 28,
            MinHeight = 28,
            Padding = new Thickness(0)
        };
        ToolTipService.SetToolTip(button, tooltip);
        return button;
    }

    private static SolidColorBrush Brush(string color)
    {
        return new SolidColorBrush(ColorHelper.FromArgb(
            255,
            Convert.ToByte(color[1..3], 16),
            Convert.ToByte(color[3..5], 16),
            Convert.ToByte(color[5..7], 16)));
    }
}
