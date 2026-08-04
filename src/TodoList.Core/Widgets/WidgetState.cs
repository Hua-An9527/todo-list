namespace TodoList.Core.Widgets;

public sealed record WidgetState(
    string WidgetKey,
    WidgetLayerMode LayerMode,
    bool IsPositionLocked,
    int Left,
    int Top,
    int Width,
    int Height,
    DateTime UpdatedAt)
{
    public static WidgetState Default(string widgetKey, int left, int top, int width, int height)
    {
        return new WidgetState(widgetKey, WidgetLayerMode.TopMost, false, left, top, width, height, DateTime.UtcNow);
    }
}
