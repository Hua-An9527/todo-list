using System.Collections.ObjectModel;
using TodoList.Core.Categories;
using TodoList.Core.Notes;
using TodoList.Core.Tasks;
using TodoList.Data.Database;
using TodoList.Data.Categories;
using TodoList.Data.Notes;
using TodoList.Data.Reminders;
using TodoList.Data.Storage;
using TodoList.Data.Tasks;
using TodoList.Data.Widgets;

namespace TodoList_App;

public static class AppData
{
    private const string WorkCategory = "\u5DE5\u4F5C";
    private const string PersonalCategory = "\u4E2A\u4EBA";
    private const string StudyCategory = "\u5B66\u4E60";

    private static DatabaseOptions? _options;
    private static SqliteTaskRepository? _taskRepository;
    private static SqliteNoteRepository? _noteRepository;
    private static SqliteCategoryRepository? _categoryRepository;
    private static AppStoragePaths? _storagePaths;

    public static ObservableCollection<TodoTask> Tasks { get; } = [];

    public static ObservableCollection<Note> Notes { get; } = [];

    public static ObservableCollection<Category> Categories { get; } = [];

    public static string DatabasePath => _storagePaths?.DatabasePath ?? "";

    public static string BackupDirectory => _storagePaths?.BackupDirectory ?? "";

    public static string LogDirectory => _storagePaths?.LogDirectory ?? "";

    public static string CrashLogPath => _storagePaths?.CrashLogPath ?? "";

    public static string SearchQuery { get; private set; } = "";

    public static event Action? SearchChanged;

    public static SqliteTaskRepository TaskRepository => _taskRepository
        ?? throw new InvalidOperationException("AppData has not been initialized.");

    public static SqliteReminderLogRepository ReminderLogRepository => _options is null
        ? throw new InvalidOperationException("AppData has not been initialized.")
        : new SqliteReminderLogRepository(_options);

    public static SqliteWidgetStateRepository WidgetStateRepository => _options is null
        ? throw new InvalidOperationException("AppData has not been initialized.")
        : new SqliteWidgetStateRepository(_options);

    public static async Task InitializeAsync()
    {
        _storagePaths = AppStoragePaths.ForCurrentUser();
        _storagePaths.EnsureCreated();

        _options = new DatabaseOptions(_storagePaths.DatabasePath);
        await DatabaseInitializer.InitializeAsync(_options);
        _taskRepository = new SqliteTaskRepository(_options);
        _noteRepository = new SqliteNoteRepository(_options);
        _categoryRepository = new SqliteCategoryRepository(_options);

        var categories = await _categoryRepository.GetAllAsync();
        Replace(Categories, categories);
        var tasks = await _taskRepository.GetAllAsync();
        var notes = await _noteRepository.GetAllAsync();
        if (tasks.Count == 0 && notes.Count == 0)
        {
            await SeedAsync();
            tasks = await _taskRepository.GetAllAsync();
            notes = await _noteRepository.GetAllAsync();
        }

        tasks = await NormalizeAndPersistTasksAsync(tasks, DateTime.Now);
        Replace(Tasks, tasks);
        Replace(Notes, notes);
    }

    public static async Task ToggleCompleteAsync(TodoTask task)
    {
        var now = DateTime.Now;
        var next = task.IsCompleted ? task.Reopen(now) : task.Complete(now);

        await SaveTaskAsync(next);
    }

    public static async Task SaveTaskAsync(TodoTask task)
    {
        if (_taskRepository is null)
        {
            return;
        }

        var normalized = task.NormalizeDeadline(DateTime.Now);
        await _taskRepository.SaveAsync(normalized);
        var index = Tasks.ToList().FindIndex(item => item.Id == normalized.Id);
        if (index >= 0)
        {
            Tasks[index] = normalized;
        }
        else
        {
            Tasks.Insert(0, normalized);
        }
    }

    public static async Task RefreshOverdueTasksAsync(DateTime now)
    {
        if (_taskRepository is null)
        {
            return;
        }

        for (var index = 0; index < Tasks.Count; index++)
        {
            var normalized = Tasks[index].NormalizeDeadline(now);
            if (ReferenceEquals(normalized, Tasks[index]))
            {
                continue;
            }

            await _taskRepository.SaveAsync(normalized);
            Tasks[index] = normalized;
        }
    }

    public static async Task MoveToTrashAsync(TodoTask task)
    {
        await SaveTaskAsync(task.MoveToTrash(DateTime.Now));
    }

    public static async Task<TodoTask> CreateQuickTaskAsync(string? title = null)
    {
        var task = QuickTaskFactory.Create(title ?? "", DateTime.Now, FindWorkCategoryId());
        await SaveTaskAsync(task);
        return task;
    }

    public static async Task SaveNoteAsync(Note note)
    {
        if (_noteRepository is null)
        {
            return;
        }

        await _noteRepository.SaveAsync(note);
        var index = Notes.ToList().FindIndex(item => item.Id == note.Id);
        if (index >= 0)
        {
            Notes[index] = note;
        }
        else
        {
            Notes.Add(note);
        }
    }

    public static async Task DeleteNoteAsync(Note note)
    {
        if (_noteRepository is null)
        {
            return;
        }

        await _noteRepository.DeleteAsync(note.Id);
        var index = Notes.ToList().FindIndex(item => item.Id == note.Id);
        if (index >= 0)
        {
            Notes.RemoveAt(index);
        }
    }

    public static void SetSearchQuery(string query)
    {
        SearchQuery = query.Trim();
        SearchChanged?.Invoke();
    }

    public static Category? FindCategory(Guid? categoryId)
    {
        return categoryId is null
            ? null
            : Categories.FirstOrDefault(category => category.Id == categoryId.Value);
    }

    public static Guid? FindWorkCategoryId()
    {
        return Categories.FirstOrDefault(category =>
            category.Name.Equals(WorkCategory, StringComparison.OrdinalIgnoreCase))?.Id;
    }

    public static async Task SaveCategoryAsync(Category category)
    {
        if (_categoryRepository is null)
        {
            return;
        }

        var error = CategoryService.Validate(Categories.ToArray(), category.Name, category.Color, category.Id);
        if (error is not null)
        {
            throw new ArgumentException(error, nameof(category));
        }

        var normalized = category with { Name = CategoryService.NormalizeName(category.Name) };
        await _categoryRepository.SaveAsync(normalized);
        Replace(Categories, await _categoryRepository.GetAllAsync());
    }

    public static async Task<IReadOnlyList<Guid>> DeleteCategoryAsync(Guid categoryId)
    {
        if (_categoryRepository is null)
        {
            return [];
        }

        var affectedTaskIds = await _categoryRepository.DeleteAsync(categoryId);
        var affected = affectedTaskIds.ToHashSet();
        for (var index = 0; index < Tasks.Count; index++)
        {
            if (affected.Contains(Tasks[index].Id))
            {
                Tasks[index] = Tasks[index] with { CategoryId = null };
            }
        }

        Replace(Categories, await _categoryRepository.GetAllAsync());
        return affectedTaskIds;
    }

    private static async Task SeedAsync()
    {
        if (_taskRepository is null || _noteRepository is null)
        {
            return;
        }

        foreach (var task in DemoTasks())
        {
            await _taskRepository.SaveAsync(task);
        }

        foreach (var note in DemoNotes())
        {
            await _noteRepository.SaveAsync(note);
        }
    }

    private static IReadOnlyList<TodoTask> DemoTasks()
    {
        var seriesId = Guid.NewGuid();
        var workCategoryId = FindCategoryByName(WorkCategory)?.Id;
        var personalCategoryId = FindCategoryByName(PersonalCategory)?.Id;
        return
        [
            CreateTask(
                "\u5B8C\u6210\u5BA2\u6237\u5408\u540C\u8BC4\u5BA1",
                "\u6838\u5BF9\u4ED8\u6B3E\u6761\u6B3E\u3001\u4EA4\u4ED8\u8282\u70B9\u548C\u98CE\u9669\u5907\u6CE8\uFF0C\u63D0\u4EA4\u6CD5\u52A1\u786E\u8BA4\u3002",
                TaskPriority.P1,
                workCategoryId,
                ["\u5408\u540C", "\u5BA2\u6237A"],
                TodoTaskType.OneTime,
                TodoTaskStatus.Pending,
                2,
                [
                    new SubtaskItem(Guid.NewGuid(), "\u6838\u5BF9\u91D1\u989D\u4E0E\u4ED8\u6B3E\u5468\u671F", true, 1),
                    new SubtaskItem(Guid.NewGuid(), "\u53D1\u9001\u7ED9\u6CD5\u52A1", false, 2)
                ]),
            CreateTask(
                "\u6574\u7406\u672C\u5468\u9879\u76EE\u5468\u62A5",
                "\u6C47\u603B\u5DF2\u5B8C\u6210\u4E8B\u9879\u3001\u5F85\u63A8\u8FDB\u4E8B\u9879\u548C\u98CE\u9669\u9879\u3002",
                TaskPriority.P2,
                workCategoryId,
                ["\u5468\u62A5"],
                TodoTaskType.Weekly,
                TodoTaskStatus.Pending,
                1,
                [new SubtaskItem(Guid.NewGuid(), "\u590D\u5236\u81EA\u52A8\u5468\u62A5\u6587\u672C", false, 1)],
                seriesId),
            CreateTask(
                "\u6D17\u8863\u670D",
                "\u628A\u4E0A\u5468\u6362\u4E0B\u6765\u7684\u8863\u670D\u6D17\u4E86\u3002",
                TaskPriority.P2,
                personalCategoryId,
                ["\u751F\u6D3B"],
                TodoTaskType.Daily,
                TodoTaskStatus.Completed,
                0),
            CreateTask(
                "\u8865\u5145\u5B63\u5EA6\u9884\u7B97\u8BF4\u660E",
                "\u5DF2\u8D85\u8FC7\u622A\u6B62\u65F6\u95F4\uFF0C\u9700\u8981\u5728\u5468\u62A5\u4E2D\u66B4\u9732\u4E3A\u8FC7\u671F\u672A\u5B8C\u6210\u3002",
                TaskPriority.P1,
                workCategoryId,
                ["\u9884\u7B97", "\u98CE\u9669"],
                TodoTaskType.OneTime,
                TodoTaskStatus.Overdue,
                1.5)
        ];
    }

    private static TodoTask CreateTask(
        string title,
        string description,
        TaskPriority priority,
        Guid? categoryId,
        IReadOnlyList<string> tags,
        TodoTaskType type,
        TodoTaskStatus status,
        double hours,
        IReadOnlyList<SubtaskItem>? subtasks = null,
        Guid? seriesId = null)
    {
        var now = new DateTime(2026, 8, 2, 9, 0, 0);
        return new TodoTask(
            Guid.NewGuid(),
            seriesId ?? Guid.NewGuid(),
            title,
            description,
            priority,
            categoryId,
            tags,
            type,
            status,
            null,
            now,
            status == TodoTaskStatus.Overdue ? new DateTime(2026, 8, 1, 12, 0, 0) : new DateTime(2026, 8, 2, 17, 30, 0),
            new DateTime(2026, 8, 2, 16, 30, 0),
            hours,
            subtasks ?? [],
            DateTime.Now,
            DateTime.Now,
            status == TodoTaskStatus.Completed ? DateTime.Now : null,
            null);
    }

    private static Category? FindCategoryByName(string name)
    {
        return Categories.FirstOrDefault(category =>
            category.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    private static IReadOnlyList<Note> DemoNotes()
    {
        return Enumerable.Range(1, 5)
            .Select(i => new Note(
                Guid.NewGuid(),
                $"\u4FBF\u7B7E{i}",
                i == 1 ? "- \u5BA2\u6237\u5E0C\u671B\u672C\u5468\u786E\u8BA4\u5408\u540C" : "",
                i,
                DateTime.Now,
                DateTime.Now))
            .ToArray();
    }

    private static async Task<IReadOnlyList<TodoTask>> NormalizeAndPersistTasksAsync(
        IEnumerable<TodoTask> tasks,
        DateTime now)
    {
        if (_taskRepository is null)
        {
            return tasks.ToArray();
        }

        var normalizedTasks = new List<TodoTask>();
        foreach (var task in tasks)
        {
            var normalized = task.NormalizeDeadline(now);
            if (!ReferenceEquals(normalized, task))
            {
                await _taskRepository.SaveAsync(normalized);
            }

            normalizedTasks.Add(normalized);
        }

        return normalizedTasks;
    }

    private static void Replace<T>(ObservableCollection<T> collection, IEnumerable<T> values)
    {
        collection.Clear();
        foreach (var value in values)
        {
            collection.Add(value);
        }
    }
}
