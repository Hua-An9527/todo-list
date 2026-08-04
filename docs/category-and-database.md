# Category Persistence And Navigation Design

## Goal

Replace task-owned category name and color snapshots with persistent category entities. Categories appear as a dedicated dynamic group in the left navigation and can be added, edited, deleted, and used to filter open tasks.

## Domain Model

Add a `Category` record with:

- `Guid Id`
- `string Name`
- `string Color`
- `int SortOrder`
- `DateTime CreatedAt`
- `DateTime UpdatedAt`

Category names are trimmed, required, and unique without regard to case. Colors are stored as validated `#RRGGBB` strings.

Replace `TodoTask.CategoryName` and `TodoTask.CategoryColor` with nullable `Guid? CategoryId`. A task with `CategoryId == null` is an uncategorized task. Task behavior does not require a category to exist.

## Database Schema

Create a `categories` table:

```sql
create table categories (
    id text primary key,
    name text not null collate nocase unique,
    color text not null,
    sort_order integer not null,
    created_at text not null,
    updated_at text not null
);
```

Replace `tasks.category_name` and `tasks.category_color` with:

```sql
category_id text null,
foreign key(category_id) references categories(id) on delete set null
```

Category deletion does not delete tasks. The category repository performs `update tasks set category_id = null` and category deletion in one transaction so behavior is correct even when SQLite foreign-key enforcement differs between connections.

## Default Categories

When the `categories` table is created for the first time, create:

- 工作: `#5b5ce2`
- 个人: `#22c55e`
- 学习: `#f59e0b`

They are ordinary categories and can be renamed or deleted. Initialization must detect whether the table already existed; it must not recreate defaults after a user deletes them.

New tasks and quick tasks select the category currently named `工作`, if it exists. Otherwise their `CategoryId` is null.

## Legacy Migration

For databases whose `tasks` table still contains `category_name` and `category_color`:

1. Begin one transaction.
2. Create `categories` if it did not exist and insert the three defaults.
3. Read nonblank legacy category names in stable creation order.
4. Match names case-insensitively to an existing/default category.
5. Create missing custom categories using the color from the earliest matching task.
6. Create `tasks_new` with nullable `category_id` and without category name/color columns.
7. Copy every task, resolving its old name to a category ID; blank names become null.
8. Replace the old tasks table with `tasks_new`.
9. Commit only after all rows are copied successfully.

Existing task IDs, recurrence series, status, dates, reminders, tags, and subtasks remain unchanged. Any migration failure rolls back both category creation and task-table replacement.

For a fresh database, create the normalized schema directly and insert defaults once.

## Repositories And Application State

Add `SqliteCategoryRepository` with operations to load and save categories plus `Task<IReadOnlyList<Guid>> DeleteAsync(Guid categoryId)`. Deletion returns the IDs of tasks changed to null so the application can update those in-memory tasks after the transaction commits.

`AppData.Categories` becomes an `ObservableCollection<Category>`. It loads before tasks and provides helpers to:

- find a category by ID;
- find the current `工作` category;
- add a category;
- update name and color;
- delete a category and clear task associations.

Task persistence reads and writes only `category_id`. UI search resolves the category name through `AppData.Categories`; no category display snapshot is copied back into `TodoTask`.

## Left Navigation

The area between 回收站 and 便签 is a dedicated category group:

1. A fixed 添加分类 command appears first with a plus icon.
2. Categories follow in `SortOrder`, then creation order.
3. Each category item shows a small color dot and its name.
4. Right-clicking a category opens a context menu with 编辑 and 删除.

Adding and editing use a Fluent `ContentDialog` containing a name input and color selection control. Duplicate or blank names keep the dialog open and display validation feedback.

Deleting shows a confirmation dialog including the number of associated tasks. Confirmation clears their category IDs and deletes the category. If the deleted category is selected, navigation moves to 全部任务.

No drag-to-reorder interaction is included in this increment. New categories receive the next `SortOrder` value.

## Category Task View

Selecting a category navigates `TasksPage` with its category ID. The page title uses the current category name and color, so edits are reflected without changing tasks.

The category view:

- includes only `Pending` and `Overdue` tasks with the selected category ID;
- excludes `Completed` and `Trash` tasks, matching 全部任务 behavior;
- supports existing search, sorting, editing, completion, deletion, and Gantt switching;
- shows the normal empty state when there are no matching tasks.

If a category no longer exists when navigation is restored, the application opens 全部任务.

## Task Editing And Display

The task dialog category picker contains 无分类 followed by categories ordered by `SortOrder`. Saving 无分类 writes a null category ID.

Task list rows and Gantt labels resolve category metadata at render time. A missing or null category displays 无分类 without a color indicator. Renaming or recoloring a category refreshes open task views and the navigation group.

## Error Handling

- Repository writes use transactions for category deletion and schema migration.
- Validation rejects blank names, duplicate names, and invalid colors before persistence.
- Database exceptions follow the existing application crash-log path.
- Observable collections update only after persistence succeeds.

## Verification

Use test-first changes for:

- category name and color validation;
- default-category creation only on first schema creation;
- category repository save, update, load, and delete;
- deletion setting related task category IDs to null;
- legacy task migration preserving task data and mapping category IDs;
- rollback when normalized task migration fails;
- nullable task category repository round trips;
- category filtering returning pending and overdue tasks only;
- quick-task behavior with and without a 工作 category.

Run only filtered Core and Data tests plus the TodoList.App x64 build. Do not run the full regression suite, per the standing user instruction.
