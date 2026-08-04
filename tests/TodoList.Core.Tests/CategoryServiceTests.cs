using TodoList.Core.Categories;

namespace TodoList.Core.Tests;

public sealed class CategoryServiceTests
{
    private static readonly DateTime Now = new(2026, 8, 4, 9, 0, 0);

    [Fact]
    public void Normalize_name_trims_whitespace()
    {
        Assert.Equal("工作", CategoryService.NormalizeName("  工作  "));
    }

    [Fact]
    public void Validate_rejects_blank_duplicate_and_invalid_color()
    {
        var existing = new[]
        {
            new Category(Guid.NewGuid(), "工作", "#5b5ce2", 1, Now, Now)
        };

        Assert.Equal("分类名称不能为空", CategoryService.Validate(existing, "  ", "#112233"));
        Assert.Equal("分类名称已存在", CategoryService.Validate(existing, " 工 作 ".Replace(" ", ""), "#112233"));
        Assert.Equal("分类颜色格式无效", CategoryService.Validate(existing, "个人", "red"));
    }

    [Fact]
    public void Validate_ignores_the_category_being_edited()
    {
        var id = Guid.NewGuid();
        var existing = new[]
        {
            new Category(id, "工作", "#5b5ce2", 1, Now, Now)
        };

        Assert.Null(CategoryService.Validate(existing, " 工作 ", "#112233", id));
    }
}
