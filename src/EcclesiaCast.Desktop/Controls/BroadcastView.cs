using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The stream as OBS or vMix gets it, to look at only: the page of «/salida»
/// in a browser that draws no window (App/Controls/BroadcastView.cs in WPF).
/// The page is laid out at 960×540 and shrunk to the box. The browser is made
/// the first time there is an <see cref="Address"/> and left on an empty page
/// without one, so it stops asking the computer; it goes away with the control.
/// Where there is no browser (<see cref="Factory"/> null) only the message shows.
/// </summary>
public sealed class BroadcastView : Panel
{
    private const int PageWidth = 960;
    private const int PageHeight = 540;
    private const string Blank = "about:blank";

    public static readonly StyledProperty<string?> AddressProperty =
        AvaloniaProperty.Register<BroadcastView, string?>(nameof(Address));

    private readonly Image _picture = new() { Stretch = Stretch.Uniform };
    private readonly TextBlock _message = new()
    {
        Foreground = new SolidColorBrush(Color.FromRgb(0x8B, 0x93, 0xA7)),
        FontSize = 12,
        TextAlignment = TextAlignment.Center,
        TextWrapping = TextWrapping.Wrap,
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
        Margin = new Thickness(16),
    };

    private IWebBrowser? _browser;
    private Task? _starting;
    private bool _attached;
    private bool _failed;

    public BroadcastView()
    {
        // Only to look at: clicks go nowhere and the page never takes the keyboard.
        IsHitTestVisible = false;
        Focusable = false;
        _message.Text = Textos.Transmision_Vista_Preparando;
        Children.Add(_picture);
        Children.Add(_message);
    }

    /// <summary>The address of the page to show; null leaves it empty.</summary>
    public string? Address
    {
        get => GetValue(AddressProperty);
        set => SetValue(AddressProperty, value);
    }

    private IWebBrowserFactory? _factory;

    /// <summary>What makes the browser; the window hands it over.</summary>
    public IWebBrowserFactory? Factory
    {
        get => _factory;
        set
        {
            _factory = value;
            Go();
        }
    }

    /// <summary>For the tests: the browser there is, once made.</summary>
    internal IWebBrowser? Browser => _browser;

    /// <summary>The message over the picture, or null when the page shows.</summary>
    internal string? Message => _message.IsVisible ? _message.Text : null;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == AddressProperty)
            Go();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        BroadcastShapeSettings.Changed -= OnShapeChanged;
        BroadcastShapeSettings.Changed += OnShapeChanged;
        Go();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _attached = false;
        BroadcastShapeSettings.Changed -= OnShapeChanged;
        Drop();
    }

    /// <summary>The shape of the stream: a vertical one is laid out 540×960, in a browser made again at that size.</summary>
    private void OnShapeChanged(object? sender, EventArgs e)
    {
        if (_browser is null || _madeVertical == BroadcastShapeSettings.IsVertical)
            return;

        Drop();
        Go();
    }

    private bool _madeVertical;

    private void Go()
    {
        if (!_attached || _failed || Factory is null)
        {
            if (Factory is null && _attached && Address is not null)
                Say(Textos.Transmision_Vista_NoSePudo);
            return;
        }

        if (_browser is { } browser)
        {
            Show(browser);
            return;
        }

        if (Address is not null)
            _starting ??= StartAsync();
    }

    private async Task StartAsync()
    {
        // Never finished before the caller has kept the task.
        await Task.Yield();
        try
        {
            var window = TopLevel.GetTopLevel(this)?.TryGetPlatformHandle()?.Handle ?? 0;
            var vertical = _madeVertical = BroadcastShapeSettings.IsVertical;
            var browser = await Factory!.CreateAsync(window,
                vertical ? PageHeight : PageWidth, vertical ? PageWidth : PageHeight);
            if (!_attached)
            {
                browser.Dispose();
                return;
            }

            _browser = browser;
            // Transparent, as OBS draws it: what is behind is the dark of the box.
            browser.DarkBackdrop = true;
            browser.FrameReady += OnFrame;
            browser.Failed += OnFailed;
            Show(browser);
            // Changed while it was being made.
            OnShapeChanged(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo abrir el navegador de la vista de la transmisión");
            _failed = true;
            Say(Textos.Transmision_Vista_NoSePudo);
        }
        finally
        {
            _starting = null;
            if (_attached && !_failed && _browser is null)
                Go();
        }
    }

    private void Show(IWebBrowser browser)
    {
        var address = Address;
        browser.IsVisible = address is not null;
        browser.Navigate(address ?? Blank);
        if (address is null)
            Say(Textos.Transmision_Vista_Apagada);
    }

    private void Say(string message)
    {
        _message.Text = message;
        _message.IsVisible = true;
        _picture.IsVisible = false;
    }

    private WriteableBitmap? _bitmap;

    /// <summary>On the browser's thread: the pixels are only good now.</summary>
    private void OnFrame(WebFrame frame)
    {
        var pixels = frame.Full;
        var size = new PixelSize(pixels.Width, pixels.Height);
        var bitmap = _bitmap?.PixelSize == size ? _bitmap
            : new WriteableBitmap(size, new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        using (var target = bitmap.Lock())
            WebLiveFeed.CopyRows(pixels.Data, pixels.Stride, target.Address, target.RowBytes, pixels.Width * 4, pixels.Height);
        _bitmap = bitmap;

        Dispatcher.UIThread.Post(() =>
        {
            // The last picture of a browser that fell in between: it would
            // come back over the message, frozen.
            if (_browser is null)
                return;

            if (Address is not null)
            {
                _picture.Source = _bitmap;
                _picture.IsVisible = true;
                _message.IsVisible = false;
                _picture.InvalidateVisual();
            }

            _browser.FrameShown();
        }, DispatcherPriority.Render);
    }

    private void OnFailed(object? sender, WebFailure failure)
    {
        if (!ReferenceEquals(sender, _browser))
            return;

        Log.Warning("La vista de la transmisión dejó de funcionar: {Failure}", failure.ToString());
        if (failure == WebFailure.PageCrashed)
        {
            _browser!.Reload();
            return;
        }

        if (failure == WebFailure.BrowserGone)
        {
            Drop();
            Say(Textos.Transmision_Vista_NoSePudo);
        }
    }

    private void Drop()
    {
        if (_browser is not { } browser)
            return;

        _browser = null;
        browser.FrameReady -= OnFrame;
        browser.Failed -= OnFailed;
        _picture.Source = null;
        browser.Dispose();
    }
}
