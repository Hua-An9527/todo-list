using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using Windows.Graphics;

namespace TodoList_App.Widgets;

internal sealed class WidgetDragRegionController
{
    private readonly FrameworkElement _dragRegion;
    private readonly InputNonClientPointerSource _pointerSource;
    private XamlRoot? _subscribedXamlRoot;
    private bool _isLocked;

    public WidgetDragRegionController(AppWindow appWindow, FrameworkElement dragRegion)
    {
        _dragRegion = dragRegion;
        _pointerSource = InputNonClientPointerSource.GetForWindowId(appWindow.Id);
        _dragRegion.Loaded += OnLoaded;
        _dragRegion.Unloaded += OnUnloaded;
        _dragRegion.SizeChanged += OnSizeChanged;
    }

    public void SetLocked(bool isLocked)
    {
        _isLocked = isLocked;
        Apply();
    }

    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        SwitchXamlRootSubscription(_dragRegion.XamlRoot);
        Apply();
    }

    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        SwitchXamlRootSubscription(null);
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs args)
    {
        Apply();
    }

    private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
    {
        Apply();
    }

    private void SwitchXamlRootSubscription(XamlRoot? xamlRoot)
    {
        if (ReferenceEquals(_subscribedXamlRoot, xamlRoot))
        {
            return;
        }

        if (_subscribedXamlRoot is not null)
        {
            _subscribedXamlRoot.Changed -= OnXamlRootChanged;
        }

        _subscribedXamlRoot = xamlRoot;
        if (_subscribedXamlRoot is not null)
        {
            _subscribedXamlRoot.Changed += OnXamlRootChanged;
        }
    }

    private void Apply()
    {
        _pointerSource.ClearRegionRects(NonClientRegionKind.Caption);
        if (_isLocked || _dragRegion.XamlRoot is null ||
            _dragRegion.ActualWidth <= 0 || _dragRegion.ActualHeight <= 0)
        {
            return;
        }

        var scale = _dragRegion.XamlRoot.RasterizationScale;
        var origin = _dragRegion.TransformToVisual(null).TransformPoint(new Point(0, 0));
        var rect = new RectInt32(
            (int)Math.Round(origin.X * scale),
            (int)Math.Round(origin.Y * scale),
            (int)Math.Round(_dragRegion.ActualWidth * scale),
            (int)Math.Round(_dragRegion.ActualHeight * scale));
        _pointerSource.SetRegionRects(NonClientRegionKind.Caption, [rect]);
    }
}
