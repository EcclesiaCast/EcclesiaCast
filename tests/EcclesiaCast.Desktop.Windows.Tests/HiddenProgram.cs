using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Threading;
using EcclesiaCast.Desktop.Windows.Web;

[assembly: CollectionBehavior(DisableTestParallelization = true)]
// One for all of them: Avalonia starts once in a process.
[assembly: AssemblyFixture(typeof(EcclesiaCast.Desktop.Windows.Tests.HiddenProgram))]

namespace EcclesiaCast.Desktop.Windows.Tests;

/// <summary>
/// Avalonia's thread with the real Windows and no window on screen: the tests
/// run on it. The «window of the operator» is one that is never shown.
/// </summary>
public sealed class HiddenProgram : IDisposable
{
    private sealed class NoApp : Application;

    private readonly CancellationTokenSource _end = new();
    private readonly Thread _thread;

    public HiddenProgram()
    {
        var ready = new TaskCompletionSource();
        _thread = new Thread(() =>
        {
            try
            {
                AppBuilder.Configure<NoApp>().UseWin32().UseSkia().UseHarfBuzz().SetupWithoutStarting();
                Window = CreateWindowExW(0x08000080, "STATIC", "prueba", 0x80000000, 0, 0, 1920, 1080, 0, 0, 0, 0);
                Dispatcher.UIThread.Post(ready.SetResult);
            }
            catch (Exception ex)
            {
                ready.SetException(ex);
                return;
            }

            Dispatcher.UIThread.MainLoop(_end.Token);
        });
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.IsBackground = true;
        _thread.Start();
        ready.Task.GetAwaiter().GetResult();
        Assert.False(IsWindowVisible(Window));
    }

    /// <summary>The window that is never shown.</summary>
    public nint Window { get; private set; }

    /// <summary>A new folder for the profile, never the person's.</summary>
    public string Folder { get; } = Directory.CreateTempSubdirectory("ecclesiacast-web-").FullName;

    private const string AskedFor = "ECCLESIACAST_PROBAR_NAVEGADOR";

    /// <summary>
    /// Runs the test on Avalonia's thread. Skipped where there is no WebView2
    /// or no picture can be taken, and on GitHub's computers unless
    /// <c>ECCLESIACAST_PROBAR_NAVEGADOR=1</c>: nobody has seen a real browser
    /// run there without a video card, and these tests go before the installer
    /// is published (release.yml).
    /// </summary>
    public async Task Run(Func<WebView2Factory, Task> test)
    {
        Assert.SkipWhen(
            Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true" && Environment.GetEnvironmentVariable(AskedFor) != "1",
            $"En GitHub sólo con {AskedFor}=1.");
        var factory = new WebView2Factory(Path.Combine(Folder, Guid.NewGuid().ToString("N")));
        Assert.SkipUnless(factory.IsRuntimeAvailable(), "Esta computadora no tiene WebView2.");
        Assert.SkipUnless(global::Windows.Graphics.Capture.GraphicsCaptureSession.IsSupported(), "Este Windows no deja tomar la imagen.");
        await Dispatcher.UIThread.InvokeAsync(() => test(factory)).WaitAsync(TimeSpan.FromSeconds(60));
    }

    /// <summary>Waits for something of the browser, which answers when it can.</summary>
    public static async Task Until(Func<bool> happened, string what)
    {
        for (var i = 0; i < 400; i++)
        {
            if (happened())
                return;
            await Task.Delay(25);
        }

        Assert.Fail("No pasó en 10 segundos: " + what);
    }

    public void Dispose()
    {
        _end.Cancel();
        _thread.Join(5000);
        _end.Dispose();
        try
        {
            Directory.Delete(Folder, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The browser is still letting go of a file: the temporary folder is cleaned by Windows.
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint CreateWindowExW(uint extended, string kind, string name, uint style,
        int x, int y, int width, int height, nint parent, nint menu, nint instance, nint data);

    [DllImport("user32.dll")]
    internal static extern bool IsWindowVisible(nint window);

    [DllImport("user32.dll")]
    internal static extern bool MoveWindow(nint window, int x, int y, int width, int height, bool repaint);
}
