using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Views;
using Xunit;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The stream seen inside the program: in the box of the PREVIEW, in the
/// Multivista and in the styles of the stream. The browser is a fake one and
/// no server is turned on: the addresses are put by hand.
/// </summary>
public sealed class BroadcastViewTests
{
    private const string Page = "http://localhost:1/salida";

    [AvaloniaFact]
    public void The_view_loads_the_page_while_it_has_an_address_and_lets_the_browser_go_with_it()
    {
        var web = new FakeWebBrowsers();
        var view = new BroadcastView { Factory = web };
        var window = new Window { Content = view, Width = 320, Height = 180 };
        window.Show();
        ScreenBenchTests.Settle();
        // Nothing to show: no browser is started.
        Assert.Empty(web.Made);

        view.Address = Page;
        ScreenBenchTests.Settle();
        var browser = Assert.Single(web.Made);
        Assert.Equal(Page, browser.Address);
        Assert.True(browser.DarkBackdrop);
        browser.Draw(0xFF336699);
        ScreenBenchTests.Settle();
        Assert.Equal(1, browser.Shown);
        Assert.Null(view.Message);

        view.Address = null;
        ScreenBenchTests.Settle();
        Assert.Equal("about:blank", browser.Address);
        Assert.False(browser.IsVisible);
        Assert.Equal("La salida para OBS está apagada.", view.Message);

        window.Close();
        Assert.True(browser.IsDisposed);
    }

    [AvaloniaFact]
    public void The_last_picture_of_a_browser_that_fell_does_not_come_back_over_the_message()
    {
        var web = new FakeWebBrowsers();
        var view = new BroadcastView { Factory = web, Address = Page };
        var window = new Window { Content = view, Width = 320, Height = 180 };
        window.Show();
        ScreenBenchTests.Settle();

        // Drawn, and before the window has shown it the browser is gone.
        web.Last.Draw(0xFF336699);
        web.Last.Fail(Presentation.Platform.WebFailure.BrowserGone);
        ScreenBenchTests.Settle();

        Assert.StartsWith("No se pudo mostrar la transmisión.", view.Message);
        window.Close();
    }

    [AvaloniaFact]
    public void Without_the_runtime_the_view_says_what_to_install()
    {
        var web = new FakeWebBrowsers { Fails = new InvalidOperationException("sin WebView2") };
        var view = new BroadcastView { Factory = web, Address = Page };
        var window = new Window { Content = view, Width = 320, Height = 180 };
        window.Show();
        ScreenBenchTests.Settle();

        Assert.StartsWith("No se pudo mostrar la transmisión.", view.Message);
        window.Close();
    }

    [AvaloniaFact]
    public void The_Multivista_has_the_stream_under_the_stage_and_says_so()
    {
        using var open = new MainWindowTests.OpenWindow();
        open.Vm.HasBroadcastView = true;
        var web = new FakeWebBrowsers();
        var window = new MultiviewWindow(open.Settings.Store) { DataContext = open.Vm, Web = web };
        window.Show();
        open.Vm.MultiviewBroadcastAddress = Page;
        ScreenBenchTests.Settle();

        Assert.True(window.FindControl<DockPanel>("BroadcastCell")!.IsVisible);
        Assert.Equal(1, Grid.GetRowSpan(window.FindControl<DockPanel>("StageCell")!));
        Assert.Equal(Page, web.Last.Address);
        Assert.Equal("Multivista · público, escenario y transmisión", window.Title);
        Assert.Equal("Multivista (público, escenario y OBS)…", open.Vm.MultiviewMenuText);
        window.Close();
        Assert.True(web.Last.IsDisposed);
    }

    [AvaloniaFact]
    public void Without_a_browser_the_Multivista_and_the_box_keep_to_two_views()
    {
        using var open = new MainWindowTests.OpenWindow();
        var window = new MultiviewWindow(open.Settings.Store) { DataContext = open.Vm };
        window.Show();
        ScreenBenchTests.Settle();

        Assert.False(window.FindControl<DockPanel>("BroadcastCell")!.IsVisible);
        Assert.Equal(3, Grid.GetRowSpan(window.FindControl<DockPanel>("StageCell")!));
        Assert.Equal("Multivista · público y escenario", window.Title);
        window.Close();

        open.Vm.PreviewShowsBroadcast = true;
        open.Vm.MergedTab = 3;
        Assert.False(open.Vm.PreviewIsBroadcast);
        Assert.Null(open.Vm.BroadcastPreviewAddress);
        Assert.False(open.Vm.IsRemoteRunning);
    }

    [AvaloniaFact]
    public async Task The_styles_of_the_stream_paint_the_page_of_OBS_over_a_made_up_camera()
    {
        using var sample = new StylesSample();
        var web = new FakeWebBrowsers();
        var (_, viewModel) = sample.Make();
        var window = new BroadcastStyleWindow(viewModel, web);
        window.Show();
        ScreenBenchTests.Settle();
        var browser = Assert.Single(web.Made);
        Assert.EndsWith("vista-estilos.html", browser.Address);

        // The page is ready once it has its paint.
        browser.ScriptResult = "\"function\"";
        await window.PageReady.WaitAsync(TimeSpan.FromSeconds(20));

        Assert.Contains(browser.Scripts, s => s.Contains("radial-gradient", StringComparison.Ordinal));
        Assert.Contains(browser.Scripts, s => s.StartsWith("paint(", StringComparison.Ordinal)
                                              && s.Contains("\"layer\":\"bible\"", StringComparison.Ordinal));
        Assert.True(window.FindControl<Button>("PlayButton")!.IsVisible);
        window.Close();
        Assert.True(browser.IsDisposed);
    }
}
