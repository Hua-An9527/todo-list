using System.Collections.Specialized;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using TodoList.Core.Categories;
using TodoList_App.Pages;
using TodoList_App.Services;
using Windows.Graphics;
using Windows.UI;

namespace TodoList_App;

public sealed partial class MainWindow : Window
{
    private readonly Action? _closedToTray;
    private readonly List<NavigationViewItem> _categoryItems = [];
    private Guid? _selectedCategoryId;

    public MainWindow(Action? closedToTray = null)
    {
        _closedToTray = closedToTray;
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBarGrid);
        TryHideNativeTitleBar();
        TryEnableMicaBackdrop();
        AppWindow.Resize(new SizeInt32(1000, 800));
        AppWindow.SetIcon("Assets/AppIcon.ico");
        AppWindow.Closing += AppWindow_Closing;
        AppData.Categories.CollectionChanged += Categories_CollectionChanged;
        RebuildCategoryNavigation();
        NavFrame.Navigate(typeof(TasksPage), "today");
    }

    private void TryHideNativeTitleBar()
    {
        try
        {
            if (AppWindow.Presenter is OverlappedPresenter presenter)
            {
                presenter.SetBorderAndTitleBar(true, false);
            }
        }
        catch
        {
        }
    }

    private void TryEnableMicaBackdrop()
    {
        try
        {
            SystemBackdrop = new MicaBackdrop();
        }
        catch
        {
            SystemBackdrop = null;
        }
    }

    public void ShowFromTray()
    {
        WindowVisibilityService.Show(this);
    }

    private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        AppData.SetSearchQuery(sender.Text);
    }

    private void CloseAppButton_Click(object sender, RoutedEventArgs e)
    {
        WindowVisibilityService.Hide(this);
        _closedToTray?.Invoke();
    }

    private void AppWindow_Closing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (App.IsExitRequested)
        {
            AppData.Categories.CollectionChanged -= Categories_CollectionChanged;
            return;
        }

        args.Cancel = true;
        WindowVisibilityService.Hide(this);
        _closedToTray?.Invoke();
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.IsSettingsSelected)
        {
            _selectedCategoryId = null;
            NavFrame.Navigate(typeof(SettingsPage));
            return;
        }

        if (args.SelectedItem is not NavigationViewItem item)
        {
            return;
        }

        if (item.Tag is CategoryNavigationParameter categoryParameter)
        {
            _selectedCategoryId = categoryParameter.CategoryId;
            NavFrame.Navigate(typeof(TasksPage), categoryParameter);
            return;
        }

        switch (item.Tag)
        {
            case "today":
            case "important":
            case "all":
            case "completed":
            case "overdue":
            case "trash":
                _selectedCategoryId = null;
                NavFrame.Navigate(typeof(TasksPage), item.Tag);
                break;
            case "add-category":
                _ = ShowCategoryDialogAsync();
                RestoreTaskSelectionAfterCommand();
                break;
            case "notes":
                _selectedCategoryId = null;
                NavFrame.Navigate(typeof(NotesPage));
                break;
            case "widgets":
                _selectedCategoryId = null;
                NavFrame.Navigate(typeof(WidgetsPage));
                break;
            case "weekly":
                _selectedCategoryId = null;
                NavFrame.Navigate(typeof(WeeklyReportPage));
                break;
            default:
                throw new InvalidOperationException($"Unknown navigation item tag: {item.Tag}");
        }
    }

    private void Categories_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RebuildCategoryNavigation();
    }

    private void RebuildCategoryNavigation()
    {
        foreach (var item in _categoryItems)
        {
            NavView.MenuItems.Remove(item);
        }

        _categoryItems.Clear();
        var insertionIndex = NavView.MenuItems.IndexOf(CategoryEndSeparator);
        foreach (var category in AppData.Categories.OrderBy(item => item.SortOrder).ThenBy(item => item.CreatedAt))
        {
            var item = CreateCategoryNavigationItem(category);
            NavView.MenuItems.Insert(insertionIndex++, item);
            _categoryItems.Add(item);
        }

        if (_selectedCategoryId is Guid selectedId)
        {
            var selectedItem = _categoryItems.FirstOrDefault(item =>
                item.Tag is CategoryNavigationParameter parameter && parameter.CategoryId == selectedId);
            if (selectedItem is not null)
            {
                NavView.SelectedItem = selectedItem;
            }
        }
    }

    private NavigationViewItem CreateCategoryNavigationItem(Category category)
    {
        var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        content.Children.Add(new Ellipse
        {
            Width = 9,
            Height = 9,
            Fill = Brush(category.Color),
            VerticalAlignment = VerticalAlignment.Center
        });
        content.Children.Add(new TextBlock { Text = category.Name, VerticalAlignment = VerticalAlignment.Center });

        var item = new NavigationViewItem
        {
            Content = content,
            Tag = new CategoryNavigationParameter(category.Id)
        };

        var menu = new MenuFlyout();
        var edit = new MenuFlyoutItem { Text = "编辑", Icon = new FontIcon { Glyph = "\uE70F" } };
        edit.Click += async (_, _) => await ShowCategoryDialogAsync(category);
        menu.Items.Add(edit);
        var delete = new MenuFlyoutItem { Text = "删除", Icon = new FontIcon { Glyph = "\uE74D" } };
        delete.Click += async (_, _) => await ConfirmDeleteCategoryAsync(category);
        menu.Items.Add(delete);
        item.ContextFlyout = menu;
        return item;
    }

    private async Task ShowCategoryDialogAsync(Category? category = null)
    {
        var nameBox = new TextBox
        {
            Header = "分类名称",
            PlaceholderText = "输入分类名称",
            Text = category?.Name ?? ""
        };
        var colorPicker = new ColorPicker
        {
            Color = ParseColor(category?.Color ?? "#5b5ce2"),
            IsAlphaEnabled = false,
            IsColorSpectrumVisible = true,
            IsColorSliderVisible = true,
            IsColorChannelTextInputVisible = true,
            IsHexInputVisible = true
        };
        var validationText = new TextBlock { Foreground = Brush("#dc2626"), TextWrapping = TextWrapping.Wrap };
        var content = new StackPanel { Spacing = 10 };
        content.Children.Add(nameBox);
        content.Children.Add(new TextBlock { Text = "分类颜色", Foreground = Brush("#667085") });
        content.Children.Add(colorPicker);
        content.Children.Add(validationText);

        var dialog = new ContentDialog
        {
            Title = category is null ? "添加分类" : "编辑分类",
            Content = content,
            PrimaryButtonText = category is null ? "添加" : "保存",
            CloseButtonText = "取消",
            XamlRoot = Content.XamlRoot
        };

        dialog.PrimaryButtonClick += async (_, args) =>
        {
            var color = ToHex(colorPicker.Color);
            var error = CategoryService.Validate(AppData.Categories.ToArray(), nameBox.Text, color, category?.Id);
            if (error is not null)
            {
                validationText.Text = error;
                args.Cancel = true;
                return;
            }

            var deferral = args.GetDeferral();
            try
            {
                var now = DateTime.Now;
                var next = category is null
                    ? new Category(
                        Guid.NewGuid(),
                        CategoryService.NormalizeName(nameBox.Text),
                        color,
                        AppData.Categories.Count == 0 ? 1 : AppData.Categories.Max(item => item.SortOrder) + 1,
                        now,
                        now)
                    : category with
                    {
                        Name = CategoryService.NormalizeName(nameBox.Text),
                        Color = color,
                        UpdatedAt = now
                    };
                await AppData.SaveCategoryAsync(next);
            }
            catch (Exception ex)
            {
                validationText.Text = ex.Message;
                args.Cancel = true;
            }
            finally
            {
                deferral.Complete();
            }
        };

        await dialog.ShowAsync();
    }

    private async Task ConfirmDeleteCategoryAsync(Category category)
    {
        var affectedCount = AppData.Tasks.Count(task => task.CategoryId == category.Id);
        var dialog = new ContentDialog
        {
            Title = $"删除分类“{category.Name}”？",
            Content = affectedCount == 0
                ? "删除后无法恢复。"
                : $"{affectedCount} 个关联任务将变为“无分类”，任务本身不会被删除。",
            PrimaryButtonText = "删除",
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = Content.XamlRoot
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        var wasSelected = _selectedCategoryId == category.Id;
        await AppData.DeleteCategoryAsync(category.Id);
        if (wasSelected)
        {
            _selectedCategoryId = null;
            NavView.SelectedItem = AllTasksNavItem;
            NavFrame.Navigate(typeof(TasksPage), "all");
        }
    }

    private void RestoreTaskSelectionAfterCommand()
    {
        NavView.SelectedItem = _selectedCategoryId is Guid categoryId
            ? _categoryItems.FirstOrDefault(item =>
                item.Tag is CategoryNavigationParameter parameter && parameter.CategoryId == categoryId)
            : AllTasksNavItem;
    }

    private static Color ParseColor(string color)
    {
        return Microsoft.UI.ColorHelper.FromArgb(
            255,
            Convert.ToByte(color[1..3], 16),
            Convert.ToByte(color[3..5], 16),
            Convert.ToByte(color[5..7], 16));
    }

    private static string ToHex(Color color)
    {
        return $"#{color.R:x2}{color.G:x2}{color.B:x2}";
    }

    private static SolidColorBrush Brush(string color)
    {
        return new SolidColorBrush(ParseColor(color));
    }
}
