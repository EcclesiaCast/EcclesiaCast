using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The place of a browser that has a window of its own
/// (<see cref="IWebWindow"/>): the HwndHost of WPF's WebView2. Windows draws it
/// over anything Avalonia paints, so it is hidden, not covered. It starts
/// hidden: an empty window would be seen until the browser is there.
/// </summary>
public sealed class WebWindowHost : NativeControlHost
{
    private nint _place;
    private TopLevel? _top;
    private IWebWindow? _browser;

    public WebWindowHost()
    {
        IsVisible = false;
        Focusable = true;
    }

    /// <summary>The browser inside, which whoever made it closes; its size follows this control.</summary>
    public IWebWindow? Browser
    {
        get => _browser;
        set
        {
            _browser = value;
            Fit();
        }
    }

    /// <summary>
    /// Makes a browser here; it is only shown when it is given to
    /// <see cref="Browser"/>. The control has to be in a window already.
    /// </summary>
    public Task<IWebWindow> MakeAsync(IWebBrowserFactory factory, WebWindowKind kind) =>
        factory.CreateWindowAsync(_place, kind);

    protected override IPlatformHandle CreateNativeControlCore(IPlatformHandle parent)
    {
        var window = base.CreateNativeControlCore(parent);
        _place = window.Handle;
        return window;
    }

    protected override void DestroyNativeControlCore(IPlatformHandle control)
    {
        _place = 0;
        base.DestroyNativeControlCore(control);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _top = TopLevel.GetTopLevel(this);
        if (_top is null)
            return;

        _top.ScalingChanged += OnScalingChanged;
        if (_top is Window window)
            window.PositionChanged += OnWindowMoved;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (_top is null)
            return;

        _top.ScalingChanged -= OnScalingChanged;
        if (_top is Window window)
            window.PositionChanged -= OnWindowMoved;
        _top = null;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BoundsProperty)
            Fit();
        else if (change.Property == IsVisibleProperty && _browser is { } browser)
            browser.IsVisible = IsVisible;
    }

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        _browser?.Focus();
    }

    private void OnScalingChanged(object? sender, EventArgs e) => Fit();

    private void OnWindowMoved(object? sender, PixelPointEventArgs e) => _browser?.WindowMoved();

    /// <summary>In pixels of the screen, the way Avalonia sizes the window it is in.</summary>
    private void Fit()
    {
        var size = PixelSize.FromSize(Bounds.Size, _top?.RenderScaling ?? 1);
        if (size is { Width: > 0, Height: > 0 })
            _browser?.Resize(size.Width, size.Height);
    }
}
