using TodoList.Core.Layout;

namespace TodoList.Core.Tests;

public sealed class ResponsiveGalleryLayoutTests
{
    [Fact]
    public void CalculatesColumnsWithoutAllowingPartialLastTile()
    {
        var columns = ResponsiveGalleryLayout.CalculateColumns(
            availableWidth: 900,
            tileWidth: 136,
            columnSpacing: 34,
            desiredColumns: 6);

        Assert.Equal(5, columns);
    }

    [Fact]
    public void KeepsAtLeastOneColumnWhenSpaceIsNarrow()
    {
        var columns = ResponsiveGalleryLayout.CalculateColumns(
            availableWidth: 100,
            tileWidth: 136,
            columnSpacing: 34,
            desiredColumns: 5);

        Assert.Equal(1, columns);
    }
}
