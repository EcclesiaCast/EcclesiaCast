using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Controls.Embedding;
using Avalonia.Layout;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Windows.Web;
using EcclesiaCast.Presentation.Platform;
using Microsoft.Web.WebView2.Core;

namespace EcclesiaCast.Desktop.Windows.Tests;

/// <summary>
/// What a page costs with the output, LIVE and PREVIEW drawing it at once, in
/// a window that is never shown. Not part of the usual run, it only measures:
/// run the program of the tests with <c>-explicit only</c>.
/// </summary>
public sealed class WebCostTests(HiddenProgram program, ITestOutputHelper output)
{
    private const string Moving = """
        <!doctype html><meta charset=utf-8><style>body{margin:0;overflow:hidden}</style><canvas id=c width=1920 height=1080></canvas><script>
        const x=c.getContext('2d');function f(t){const g=x.createLinearGradient(0,0,1920,1080);
        g.addColorStop(0,'hsl('+(t/20%360)+' 80% 50%)');g.addColorStop(1,'hsl('+((t/20+120)%360)+' 80% 40%)');
        x.fillStyle=g;x.fillRect(0,0,1920,1080);x.fillStyle='#fff';
        for(let i=0;i<60;i++){x.beginPath();x.arc((t/3+i*97)%1920,540+400*Math.sin(t/700+i),18,0,7);x.fill()}
        requestAnimationFrame(f)}requestAnimationFrame(f)</script>
        """;

    [Theory(Explicit = true)]
    [InlineData("quieta")]
    [InlineData("en movimiento")]
    public Task Cost(string kind) => program.Run(async factory =>
    {
        var path = Path.Combine(program.Folder, "medida.html");
        File.WriteAllText(path, kind == "quieta" ? "<body style='background:#246'><h1>Quieta</h1>" : Moving);

        var page = new MediaItem { Id = -900, Name = "Página", Type = MediaType.Web, Scaling = MediaScaling.Fit };
        var panel = new StackPanel();
        // At the 125 % of the screen it was measured on: 1920, 600 and 480 real pixels.
        foreach (var (width, isOutput) in new[] { (1536.0, true), (480.0, false), (384.0, false) })
        {
            panel.Children.Add(new ProjectedView
            {
                Width = width, Height = width * 9 / 16, HorizontalAlignment = HorizontalAlignment.Left,
                IsLiveOutput = isOutput, BackgroundMedia = page,
            });
        }

        using var root = new EmbeddableControlRoot { Content = panel };
        var window = root.TryGetPlatformHandle()!.Handle;
        HiddenProgram.MoveWindow(window, 0, 0, 1920, 1700, false);
        root.Prepare();
        root.StartRendering();
        Assert.False(HiddenProgram.IsWindowVisible(window));

        using var browser = (WebView2Browser)await factory.CreateAsync(program.Window, 1920, 1080);
        WebLiveFeed.Attach(browser);
        var frames = 0;
        WebLiveFeed.FrameWritten += (_, _) => frames++;
        browser.Navigate(new Uri(path).AbsoluteUri);
        await Task.Delay(3000);

        var ids = browser.Processes.Select(p => p.Id).ToList();
        var before = (Own: Used([Environment.ProcessId]), Web: Used(ids));
        frames = 0;
        var clock = Stopwatch.StartNew();
        await Task.Delay(5000);
        var ms = clock.Elapsed.TotalMilliseconds;
        output.WriteLine(
            $"{kind}: {frames / ms * 1000:0.0} cuadros/s · programa {(Used([Environment.ProcessId]) - before.Own) / ms:P1}"
            + $" y navegador {(Used(ids) - before.Web) / ms:P1} de un núcleo"
            + $" · {Megabytes([Environment.ProcessId])}+{Megabytes(ids)} MB · escala {root.RenderScaling}");
        WebLiveFeed.Detach();
    });

    /// <summary>The file to measure with: a 1080p video of this computer, longer than half a minute.</summary>
    private const string VideoVariable = "ECCLESIACAST_VIDEO_DE_MEDIDA";

    /// <summary>
    /// A 1080p video inside a page, by the two ways there are: its pictures
    /// copied into the output, as the web panel's page, or drawn by the
    /// browser itself in a window of its own inside the output's, as WPF.
    /// </summary>
    [Theory(Explicit = true)]
    [InlineData("copiado")]
    [InlineData("en su ventana")]
    public Task Video_cost(string way) => program.Run(async factory =>
    {
        var video = Environment.GetEnvironmentVariable(VideoVariable);
        Assert.SkipUnless(File.Exists(video), $"Falta {VideoVariable}, con el video a medir.");
        var path = Path.Combine(program.Folder, "video.html");
        File.WriteAllText(path, $$"""
            <!doctype html><style>body{margin:0;background:#000;overflow:hidden}video{width:100vw;height:100vh}</style>
            <video id=v autoplay muted loop src='{{new Uri(video!).AbsoluteUri}}'></video>
            <script>n=0;(function f(){v.requestVideoFrameCallback(()=>{n++;f()})})()</script>
            """);

        using var root = new EmbeddableControlRoot
        {
            Content = new ProjectedView
            {
                Width = 1536, Height = 864, HorizontalAlignment = HorizontalAlignment.Left, IsLiveOutput = true,
                BackgroundMedia = new MediaItem { Id = -900, Name = "Página", Type = MediaType.Web, Scaling = MediaScaling.Fit },
            },
        };
        var window = root.TryGetPlatformHandle()!.Handle;
        HiddenProgram.MoveWindow(window, 0, 0, 1920, 1080, false);
        root.Prepare();
        root.StartRendering();
        Assert.False(HiddenProgram.IsWindowVisible(window));

        var frames = 0;
        void Count(object? sender, EventArgs e) => frames++;
        WebLiveFeed.FrameWritten += Count;

        CoreWebView2 core;
        IDisposable made;
        if (way == "copiado")
        {
            var browser = (WebView2Browser)await factory.CreateAsync(window, 1920, 1080);
            made = browser;
            core = browser.Core;
            WebLiveFeed.Attach(browser);
        }
        else
        {
            // In the place the output gives it, which is a window of Avalonia's in between.
            var place = new WebWindowHost { Width = 1536, Height = 864, HorizontalAlignment = HorizontalAlignment.Left };
            root.Content = place;
            await Task.Delay(300);
            var own = (WebView2Window)await place.MakeAsync(factory, WebWindowKind.Player);
            made = own;
            place.Browser = own;
            place.IsVisible = true;
            core = own.Core;
        }

        core.Navigate(new Uri(path).AbsoluteUri);
        await Task.Delay(4000);
        var ids = core.Environment.GetProcessInfos().Select(p => p.ProcessId).ToList();
        for (var i = 0; i < 3; i++)
        {
            await core.ExecuteScriptAsync("n=0;d=v.getVideoPlaybackQuality().droppedVideoFrames");
            frames = 0;
            var before = (Own: Used([Environment.ProcessId]), Web: Used(ids));
            var clock = Stopwatch.StartNew();
            await Task.Delay(5000);
            var ms = clock.Elapsed.TotalMilliseconds;
            var after = (Own: Used([Environment.ProcessId]), Web: Used(ids));
            var seen = await core.ExecuteScriptAsync("n+' dibujados, '+(v.getVideoPlaybackQuality().droppedVideoFrames-d)+' perdidos'");
            output.WriteLine($"{way}: el navegador, {seen} en {ms:0} ms · en la salida {frames / ms * 1000:0.0} cuadros/s"
                + $" · programa {(after.Own - before.Own) / ms:P1} y navegador {(after.Web - before.Web) / ms:P1} de un núcleo");
        }

        WebLiveFeed.FrameWritten -= Count;
        WebLiveFeed.Detach();
        made.Dispose();
    });

    private static double Used(IEnumerable<int> ids) => Sum(ids, p => p.TotalProcessorTime.TotalMilliseconds);

    private static int Megabytes(IEnumerable<int> ids) => (int)(Sum(ids, p => p.PrivateMemorySize64) / 1048576);

    private static double Sum(IEnumerable<int> ids, Func<Process, double> what) => ids.Sum(id =>
    {
        try
        {
            using var process = Process.GetProcessById(id);
            return what(process);
        }
        catch (ArgumentException)
        {
            return 0;
        }
    });
}
