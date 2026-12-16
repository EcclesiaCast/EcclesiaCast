using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EcclesiaCast.App.Services;
using Microsoft.Web.WebView2.Wpf;
using Serilog;

namespace EcclesiaCast.App.Controls;

/// <summary>
/// The TRANSMISIÓN tab: the very page OBS or vMix loads («/salida», with
/// everything), so the operator sees what goes out on the stream (a name
/// plate only for the stream, the transitions of the stream, its styles)
/// while LIVE keeps showing the projector.
///
/// The browser is a <see cref="WebView2CompositionControl"/>, which draws into
/// WPF and can be scaled and covered like any other picture. It is laid out at
/// 960×540 (the page sizes everything in parts of the screen, so it looks the
/// same as at 1920×1080 for half the drawing) and shrunk to the box. Created
/// the first time the tab is shown; with no <see cref="Address"/> it is left on
/// an empty page, so it stops asking the computer three times a second.
/// </summary>
public sealed class BroadcastView : Grid
{
    private const int PageWidth = 960;
    private const int PageHeight = 540;

    public static readonly DependencyProperty AddressProperty = DependencyProperty.Register(
        nameof(Address), typeof(string), typeof(BroadcastView),
        new PropertyMetadata(null, (d, _) => ((BroadcastView)d).Go()));

    private readonly Viewbox _box = new() { Stretch = Stretch.Uniform };
    private readonly TextBlock _message = new()
    {
        Foreground = new SolidColorBrush(Color.FromRgb(0x8B, 0x93, 0xA7)),
        FontSize = 12,
        TextAlignment = TextAlignment.Center,
        TextWrapping = TextWrapping.Wrap,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(16),
        Text = "Preparando la vista de la transmisión…",
    };

    private WebView2CompositionControl? _web;
    private Task? _starting;
    private bool _failed;

    public BroadcastView()
    {
        // Only to look at: clicks go nowhere and the page never takes the keyboard.
        IsHitTestVisible = false;
        Focusable = false;
        Children.Add(_box);
        Children.Add(_message);

        // The shape of the stream (tanda T): a vertical stream is laid out 540×960.
        Loaded += (_, _) =>
        {
            BroadcastShapeSettings.Changed -= OnShapeChanged;
            BroadcastShapeSettings.Changed += OnShapeChanged;
            ApplyShape();
        };
        Unloaded += (_, _) => BroadcastShapeSettings.Changed -= OnShapeChanged;
    }

    private void OnShapeChanged(object? sender, EventArgs e) => ApplyShape();

    private void ApplyShape()
    {
        if (_web is null)
            return;

        var vertical = BroadcastShapeSettings.IsVertical;
        _web.Width = vertical ? PageHeight : PageWidth;
        _web.Height = vertical ? PageWidth : PageHeight;
    }

    /// <summary>The address of the page to show; null leaves it empty.</summary>
    public string? Address
    {
        get => (string?)GetValue(AddressProperty);
        set => SetValue(AddressProperty, value);
    }

    private async void Go()
    {
        try
        {
            var address = Address;
            if (address is null && _starting is null)
                return;

            if (_failed)
                return;

            _starting ??= StartAsync();
            await _starting;
            if (_web?.CoreWebView2 is not { } core || !ReferenceEquals(address, Address))
                return;

            _message.Visibility = address is null ? Visibility.Visible : Visibility.Collapsed;
            _message.Text = "La salida para OBS está apagada.";
            core.Navigate(address ?? "about:blank");
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo mostrar la vista de la transmisión");
        }
    }

    private async Task StartAsync()
    {
        try
        {
            _web = new WebView2CompositionControl
            {
                Width = PageWidth,
                Height = PageHeight,
                // Transparent, as OBS draws it: what is behind is the dark of the box.
                DefaultBackgroundColor = System.Drawing.Color.Transparent,
                Focusable = false,
            };
            _box.Child = _web;
            ApplyShape();

            await _web.EnsureCoreWebView2Async(await WebViewProfile.GetEnvironmentAsync());
            var core = _web.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.NavigationCompleted += (_, e) =>
            {
                if (Address is not null)
                    _message.Visibility = Visibility.Collapsed;
            };
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo abrir el navegador de la vista de la transmisión");
            _failed = true;
            _box.Child = null;
            _web = null;
            _message.Text = "No se pudo mostrar la transmisión.\nInstalá el runtime de WebView2 (Microsoft Edge WebView2) y volvé a probar.";
            _message.Visibility = Visibility.Visible;
        }
    }
}
