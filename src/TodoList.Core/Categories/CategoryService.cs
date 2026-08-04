using System.Text.RegularExpressions;

namespace TodoList.Core.Categories;

public static partial class CategoryService
{
    public static string NormalizeName(string categoryName)
    {
        return categoryName.Trim();
    }

    public static string? Validate(
        IReadOnlyList<Category> existingCategories,
        string categoryName,
        string color,
        Guid? excludedCategoryId = null)
    {
        var name = NormalizeName(categoryName);
        if (string.IsNullOrWhiteSpace(name))
        {
            return "分类名称不能为空";
        }

        if (existingCategories.Any(category =>
                category.Id != excludedCategoryId &&
                category.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            return "分类名称已存在";
        }

        return ColorPattern().IsMatch(color) ? null : "分类颜色格式无效";
    }

    [GeneratedRegex("^#[0-9a-fA-F]{6}$", RegexOptions.CultureInvariant)]
    private static partial Regex ColorPattern();
}
