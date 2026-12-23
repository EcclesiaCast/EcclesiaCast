using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// An embedded YouTube browser: the operator signs in with the church's own
/// account (Premium plays without ads) and can search and pick videos to add
/// to the library. The session lives in the app's browser profile, the same
/// one of the output and of WPF. Its address and what is typed in it are never
/// written down.
/// </summary>
public sealed partial class YouTubeBrowserWindow : Window
{
    private const string Home = "https://www.youtube.com/";
    private const int F4 = 0x73;

    private readonly IWebBrowserFactory _factory;
    private IWebWindow? _browser;
    private bool _closed;

    /// <summary>When the browser there is now started (the tests move it back).</summary>
    internal DateTime StartedAt { get; set; }

    public YouTubeBrowserWindow(IWebBrowserFactory factory)
    {
        InitializeComponent();
        _factory = factory;
        ShowSound();

        // Posted: failing at once would close the window while it is still opening.
        Opened += (_, _) => Dispatcher.UIThread.Post(async () => await StartAsync(Home));
        Closed += (_, _) =>
        {
            _closed = true;
            DropBrowser();
        };
    }

    /// <summary>Video ids the operator chose to add.</summary>
    public List<string> AddedVideoIds { get; } = [];

    private async Task StartAsync(string address)
    {
        try
        {
            // Silent from the start (the kind says so): searching must not play
            // over what is on the screen. The button at the top turns it on.
            var browser = await Place.MakeAsync(_factory, WebWindowKind.Browser);
            if (_closed)
            {
                browser.Dispose();
                return;
            }

            _browser = browser;
            StartedAt = DateTime.UtcNow;
            browser.Failed += OnFailed;
            browser.KeyPressed += OnKeyPressed;
            browser.FocusLeft += OnFocusLeft;
            Place.Browser = browser;
            Place.IsVisible = true;
            ShowSound();
            browser.Navigate(address);
            browser.Focus();
        }
        catch (Exception ex) when (_closed)
        {
            Log.Debug(ex, "La ventana de YouTube se cerró mientras se abría");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "No se pudo abrir el navegador de YouTube");
            Notice.Show(Textos.YouTube_Ventana_SinNavegador, Textos.YouTube_Ventana_SinNavegador_Titulo, NoticeKind.Warning);
            Close();
        }
    }

    private void DropBrowser()
    {
        Place.IsVisible = false;
        Place.Browser = null;
        var browser = _browser;
        _browser = null;
        browser?.Dispose();
    }

    /// <summary>
    /// The page or the browser went away: another one opens at the same page
    /// (WPF is left with an empty window), unless this one had just started.
    /// </summary>
    private async void OnFailed(object? sender, WebFailure failure)
    {
        if (!ReferenceEquals(sender, _browser) || failure == WebFailure.PageHung)
            return;

        var address = _browser?.Address ?? Home;
        var again = DateTime.UtcNow - StartedAt >= WebPanel.FallsAgain;
        DropBrowser();
        if (again)
        {
            await StartAsync(address);
            return;
        }

        Notice.Show(Textos.YouTube_Ventana_SeCerro, Textos.YouTube_Ventana_SinNavegador_Titulo, NoticeKind.Warning);
        Close();
    }

    /// <summary>Alt+F4 with the keyboard in the page closes this window; in WPF, too.</summary>
    private void OnKeyPressed(object? sender, WebKeyPressed e)
    {
        if (e is not { VirtualKey: F4, Alt: true })
            return;

        e.Handled = true;
        Dispatcher.UIThread.Post(Close);
    }

    /// <summary>Tab went past the end of the page.</summary>
    private void OnFocusLeft(object? sender, EventArgs e) => BackButton.Focus(NavigationMethod.Tab);

    private void Back_Click(object? sender, RoutedEventArgs e)
    {
        if (_browser is { CanGoBack: true } browser)
            browser.GoBack();
    }

    private void Forward_Click(object? sender, RoutedEventArgs e)
    {
        if (_browser is { CanGoForward: true } browser)
            browser.GoForward();
    }

    private void Sound_Click(object? sender, RoutedEventArgs e)
    {
        if (_browser is not { } browser)
            return;

        browser.IsMuted = !browser.IsMuted;
        ShowSound();
    }

    private void ShowSound()
    {
        var muted = _browser?.IsMuted ?? true;
        SoundText.Text = muted ? Textos.YouTube_Ventana_SinSonido : Textos.YouTube_Ventana_ConSonido;
        SoundSign.Data = (Geometry?)this.FindResource(muted ? "MutedSign" : "SpeakerSign");
        ToolTip.SetTip(SoundButton, muted ? Textos.YouTube_Ventana_SinSonido_Ayuda : Textos.YouTube_Ventana_ConSonido_Ayuda);
    }

    private void Home_Click(object? sender, RoutedEventArgs e) => _browser?.Navigate(Home);

    private void AddCurrent_Click(object? sender, RoutedEventArgs e)
    {
        var id = YouTubeUrl.TryParseVideoId(_browser?.Address);
        if (id is null)
        {
            Notice.Show(Textos.YouTube_Ventana_NoEsVideo);
            return;
        }

        if (!AddedVideoIds.Contains(id))
            AddedVideoIds.Add(id);

        Close();
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => Close();
}
