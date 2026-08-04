namespace TodoList.Core.Layout;

public static class ResponsiveGalleryLayout
{
    public static int CalculateColumns(double availableWidth, double tileWidth, double columnSpacing, int desiredColumns)
    {
        if (desiredColumns <= 1 || availableWidth <= 0 || tileWidth <= 0)
        {
            return 1;
        }

        for (var columns = desiredColumns; columns > 1; columns--)
        {
            var requiredWidth = columns * tileWidth + (columns - 1) * columnSpacing;
            if (requiredWidth <= availableWidth)
            {
                return columns;
            }
        }

        return 1;
    }
}
