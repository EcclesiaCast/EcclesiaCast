using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Controls.Embedding;
using Avalonia.Layout;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Windows.Web;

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
