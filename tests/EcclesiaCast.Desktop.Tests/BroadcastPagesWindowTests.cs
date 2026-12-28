using System.Net;
using System.Net.Sockets;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Remote;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// «Salida para OBS o vMix» (batch 28z), over a real server that listens to
/// this computer only, so nothing is asked of the firewall: each address is
/// copied with its button and then asked for.
/// </summary>
public sealed class BroadcastPagesWindowTests
{
    private static int FreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

    /// <summary>A click of the mouse, where the control is once the window has settled.</summary>
    private static void Click(Window window, Control control)
    {
        control.BringIntoView();
        ScreenBenchTests.Settle();
        var at = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        ScreenBenchTests.Settle();
    }

    private static T Named<T>(Window window, string name) where T : Control => window.FindControl<T>(name)!;

    private static Button Layer(Window window, string tag) =>
        window.GetVisualDescendants().OfType<Button>().Single(b => b.Classes.Contains("layer") && Equals(b.Tag, tag));

    private static BroadcastWindow Shown(IRemoteAccess access, RecordingClipboard clipboard,
        MemorySettings? settings = null, PlatformSystem system = PlatformSystem.Windows)
    {
        var window = new BroadcastWindow(new BroadcastPagesViewModel(access, _ => { }, clipboard, system)
        {
            Settings = settings ?? new MemorySettings(),
        }, () => { });
        window.Show();
        ScreenBenchTests.Settle();
        return window;
    }

    /// <summary>Asks the server of this computer for an address, under the name the address gives.</summary>
    private static async Task<string> Ask(HttpClient http, string address)
    {
        var uri = new Uri(address);
        using var request = new HttpRequestMessage(HttpMethod.Get,
            new UriBuilder(uri) { Host = "127.0.0.1" }.Uri);
        request.Headers.Host = uri.Authority;
        using var answer = await http.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        return await answer.Content.ReadAsStringAsync();
    }

    [AvaloniaFact]
    public async Task Every_address_is_copied_with_its_button_and_answers_with_what_it_says()
    {
        using var open = new MainWindowTests.OpenWindow();
        using var server = new RemoteControlServer((IRemoteHost)open.Vm) { ListenOn = IPAddress.Loopback };
        Assert.True(server.Start(FreePort(), "1111", "2222"));
        var clipboard = new RecordingClipboard();
        var window = Shown(server, clipboard);
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        var name = StreamAddress.NetworkName(Environment.MachineName, OperatingSystem.IsMacOS());

        // The general page: on this computer, by name and by number.
        foreach (var (button, box, host) in new[]
                 {
                     ("CopyButton", "BroadcastBox", "localhost"),
                     ("CopyNameButton", "NameBox", name),
                     ("CopyIpButton", "IpBox", RemoteControlServer.LocalAddress()),
                 })
        {
            if (!Named<Button>(window, button).IsEffectivelyVisible)
                continue; // no network here: the number is not offered
            Click(window, Named<Button>(window, button));
            var copied = clipboard.Copied[^1];
            Assert.Equal(Named<TextBox>(window, box).Text, copied);
            Assert.Equal($"http://{host}:{server.Port}/salida?pin=2222".ToLowerInvariant(), copied.ToLowerInvariant());
            Assert.Contains("<!doctype html>", (await Ask(http, copied)).ToLowerInvariant());
            Assert.Equal("✓ Copiada.", Named<TextBlock>(window, "AddressCopied").Text);
        }

        // The whole screen and each layer, for wherever OBS is.
        var targets = new List<(string Radio, string Host)> { ("ThisPcTarget", "localhost"), ("NameTarget", name) };
        if (server.HasNetwork)
            targets.Add(("IpTarget", RemoteControlServer.LocalAddress()));
        foreach (var (radio, host) in targets)
        {
            Click(window, Named<RadioButton>(window, radio));
            Click(window, Named<Button>(window, "CopyScreenButton"));
            var screen = clipboard.Copied[^1];
            Assert.Equal($"http://{host}:{server.Port}/salida/pantalla?pin=2222".ToLowerInvariant(),
                screen.ToLowerInvariant());
            Assert.Contains("Pantalla completa", await Ask(http, screen));
            Assert.Equal("✓ Copiada.", Named<TextBlock>(window, "ScreenCopied").Text);
            Assert.Equal(string.Empty, Named<TextBlock>(window, "AddressCopied").Text);

            foreach (var (tag, path) in new[]
                     {
                         ("Bible", "/salida/biblia"), ("Songs", "/salida/canciones"),
                         ("Sermons", "/salida/sermones"), ("Announcements", "/salida/anuncios"),
                         ("Plates", "/salida/placas"),
                     })
            {
                var before = clipboard.Copied.Count;
                Click(window, Layer(window, tag));
                Assert.Equal(before + 1, clipboard.Copied.Count);
                var address = new Uri(clipboard.Copied[^1]);
                Assert.Equal(host, address.Host, ignoreCase: true);
                Assert.Equal(path, address.AbsolutePath);
                Assert.Contains("<!doctype html>", (await Ask(http, address.ToString())).ToLowerInvariant());
                Assert.StartsWith("✓ Copiada.", Named<TextBlock>(window, "ChannelCopied").Text);
            }
        }

        // Choosing another place forgets what was said.
        Click(window, Named<RadioButton>(window, "ThisPcTarget"));
        Assert.Equal(string.Empty, Named<TextBlock>(window, "ChannelCopied").Text);
        Assert.Equal(string.Empty, Named<TextBlock>(window, "ScreenCopied").Text);
        window.Close();

        // With the server off the address copied before answers nobody.
        server.Stop();
        await Assert.ThrowsAnyAsync<HttpRequestException>(() => Ask(http, clipboard.Copied[0]));
    }

    [AvaloniaFact]
    public async Task The_shape_is_chosen_told_saved_and_reaches_the_page_of_obs()
    {
        var settings = new MemorySettings();
        using var open = new MainWindowTests.OpenWindow();
        using var server = new RemoteControlServer((IRemoteHost)open.Vm) { ListenOn = IPAddress.Loopback };
        Assert.True(server.Start(FreePort(), "1111", "2222"));
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        var output = $"http://localhost:{server.Port}/api/output?pin=2222&canal=";
        try
        {
            var window = Shown(server, new RecordingClipboard(), settings);
            Assert.True(Named<RadioButton>(window, "HorizontalShape").IsChecked);
            Assert.Contains("ancho 1920 y alto 1080", Named<TextBlock>(window, "ObsSizeText").Text);
            Assert.Contains("\"vertical\":false", await Ask(http, output));

            Click(window, Named<RadioButton>(window, "VerticalShape"));
            Assert.True(BroadcastShapeSettings.IsVertical);
            Assert.Contains("ancho 1080 y alto 1920", Named<TextBlock>(window, "ObsSizeText").Text);
            Assert.Contains("\"vertical\":true", await Ask(http, output));
            window.Close();

            // Opened again, over what was saved.
            BroadcastShapeSettings.Load(settings);
            var again = Shown(server, new RecordingClipboard(), settings);
            Assert.True(Named<RadioButton>(again, "VerticalShape").IsChecked);
            Assert.False(Named<RadioButton>(again, "HorizontalShape").IsChecked);

            Click(again, Named<RadioButton>(again, "HorizontalShape"));
            Assert.Contains("ancho 1920 y alto 1080", Named<TextBlock>(again, "ObsSizeText").Text);
            Assert.Contains("\"vertical\":false", await Ask(http, output));
            again.Close();
        }
        finally
        {
            BroadcastShapeSettings.Set(vertical: false, settings);
        }
    }

    [AvaloniaFact]
    public void With_no_network_the_number_is_neither_shown_nor_left_chosen()
    {
        var access = new BroadcastSamples.Access();
        var window = Shown(access, new RecordingClipboard());
        Click(window, Named<RadioButton>(window, "IpTarget"));
        Assert.Contains("192.168.0.25", Named<TextBox>(window, "ScreenBox").Text);

        // The cable comes out, and the window shows its addresses again.
        access.HasNetwork = false;
        using (new AnsweringNotices(yes: true))
            Click(window, Named<Button>(window, "ChangeObsPinButton"));

        Assert.False(Named<StackPanel>(window, "IpPanel").IsVisible);
        Assert.False(Named<RadioButton>(window, "IpTarget").IsVisible);
        Assert.True(Named<RadioButton>(window, "ThisPcTarget").IsChecked);
        Assert.StartsWith("http://localhost:", Named<TextBox>(window, "ScreenBox").Text);
        window.Close();
    }

    [AvaloniaFact]
    public void A_new_pin_shows_in_every_address_and_no_changes_nothing()
    {
        var window = Shown(new BroadcastSamples.Access(), new RecordingClipboard());
        var boxes = new[] { "BroadcastBox", "NameBox", "IpBox", "ScreenBox" };
        var before = boxes.Select(b => Named<TextBox>(window, b).Text).ToList();

        using (new AnsweringNotices(yes: false))
            Click(window, Named<Button>(window, "ChangeObsPinButton"));
        Assert.Equal(before, boxes.Select(b => Named<TextBox>(window, b).Text));

        using (new AnsweringNotices(yes: true))
            Click(window, Named<Button>(window, "ChangeObsPinButton"));
        Assert.All(boxes, b => Assert.EndsWith("pin=2648", Named<TextBox>(window, b).Text));
        Assert.StartsWith("✓ PIN de OBS cambiado.", Named<TextBlock>(window, "ChannelCopied").Text);
        window.Close();
    }

    /// <summary>
    /// Review of batch 28z: on a notebook of 1366×768 at 150 % the window (910
    /// wide and less than 460 tall) scrolls, nothing is cut to the sides and
    /// the last button is reached.
    /// </summary>
    [AvaloniaTheory]
    [InlineData("es")]
    [InlineData("en")]
    [InlineData("it")]
    [InlineData("pt-BR")]
    [InlineData("qps-ploc")]
    public void On_a_small_screen_it_scrolls_and_nothing_is_cut(string language)
    {
        using var _ = new LanguageSettingsTests.InLanguage(language);
        var window = Shown(new BroadcastSamples.Access(), new RecordingClipboard());
        (window.MaxWidth, window.MaxHeight) = ScreenFit.Room(1366, 720, 1.5);
        ScreenBenchTests.Settle();
        ScreenBenchTests.Settle();
        Assert.InRange(window.Bounds.Width, 880, 910);
        Assert.InRange(window.Bounds.Height, 400, 464);

        var scroll = Named<ScrollViewer>(window, "Scroller");
        Assert.True(scroll.Extent.Height > scroll.Viewport.Height);
        foreach (var control in window.GetVisualDescendants().OfType<Control>()
                     .Where(c => c is Button or TextBox or CheckBox or RadioButton or TextBlock && c.IsEffectivelyVisible))
        {
            var parent = (Control)control.GetVisualParent()!;
            var left = control.TranslatePoint(default, window)!.Value.X;
            Assert.True(left >= -0.5 && left + control.Bounds.Width <= window.Bounds.Width + 0.5,
                $"{control.GetType().Name} {control.Name}: {left} + {control.Bounds.Width}");
            if (control is TextBlock text)
                Assert.True(text.TextLayout.Width <= text.Bounds.Width + 0.5, $"Cortado: {text.Text}");
            else
                Assert.True(control.Bounds.Right <= parent.Bounds.Width + 0.5, $"{control.Name} se sale de su lugar");
        }

        var closed = false;
        window.Closed += (_, _) => closed = true;
        Click(window, Named<Button>(window, "DoneButton"));
        Assert.True(closed);
    }

    /// <summary>It is placed with the size it has before it opens, so the limit cannot wait until it is open.</summary>
    [AvaloniaFact]
    public void It_knows_the_size_of_the_screen_before_it_opens()
    {
        var window = new BroadcastWindow(new BroadcastPagesViewModel(new BroadcastSamples.Access(), _ => { }, new RecordingClipboard()), () => { });
        var screen = window.Screens.Primary!;
        var room = ScreenFit.Room(screen.WorkingArea.Width, screen.WorkingArea.Height, screen.Scaling);

        Assert.Equal(room, (window.MaxWidth, window.MaxHeight));
        Assert.True(room.Height < screen.WorkingArea.Height);
    }

    /// <summary>A Mac hands out its name with «.local»: the server lets that name in, and no other.</summary>
    [AvaloniaFact]
    public async Task The_address_a_Mac_hands_out_is_answered()
    {
        using var open = new MainWindowTests.OpenWindow();
        using var server = new RemoteControlServer((IRemoteHost)open.Vm) { ListenOn = IPAddress.Loopback };
        Assert.True(server.Start(FreePort(), "1111", "2222"));
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        string Address(string host) => StreamAddress.Build(StreamHost.ByName, host, "", server.Port, "/salida", "2222");

        await Ask(http, Address(StreamAddress.NetworkName(Environment.MachineName, mac: true)));

        using var request = new HttpRequestMessage(HttpMethod.Get, Address("127.0.0.1"));
        request.Headers.Host = "otra-iglesia.local";
        using var refused = await http.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
    }

    /// <summary>The program itself listens to the network, as always: only the tests keep it to this computer.</summary>
    [AvaloniaFact]
    public void The_program_listens_to_the_network_and_the_tests_do_not_change_that()
    {
        using var open = new MainWindowTests.OpenWindow();
        using var server = new RemoteControlServer((IRemoteHost)open.Vm);
        Assert.Equal(IPAddress.Any, server.ListenOn);
    }

    [AvaloniaFact]
    public void On_a_Mac_the_window_speaks_of_the_Mac()
    {
        using var mac = CommandKey.Simulate(KeyModifiers.Meta);
        var window = Shown(new BroadcastSamples.Access(), new RecordingClipboard(),
            system: CommandKey.System);
        var said = string.Join('\n', window.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));

        Assert.Contains("macOS", said);
        Assert.DoesNotContain("Windows", said);
        Assert.DoesNotContain("esta misma PC", said);
        Assert.DoesNotContain("otra PC", said + string.Join('\n', window.GetVisualDescendants().OfType<RadioButton>().Select(r => r.Content)));
        Assert.Contains("esta misma Mac", said);
        Assert.Contains("al reiniciar la Mac", said);
        window.Close();
    }
}
