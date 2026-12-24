using Avalonia.Interactivity;
using EcclesiaCast.Core.Remote;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// The preview of the styles, as in WPF: the very page OBS loads, drawn over a
/// made-up camera and painted by the window (it asks no server). Only where
/// the program has a browser; elsewhere the window keeps its note.
/// </summary>
public sealed partial class BroadcastStyleWindow
{
    /// <summary>A stage-like backdrop (violet and dark blue with lights) so the plates can be judged against something.</summary>
    private const string FakeCamera =
        "document.documentElement.style.background = " // no se traduce
        + "'radial-gradient(40% 50% at 18% 30%, rgba(255,190,90,.55), transparent 70%),"
        + "radial-gradient(35% 45% at 82% 22%, rgba(120,170,255,.5), transparent 70%),"
        + "radial-gradient(60% 40% at 50% 105%, rgba(255,255,255,.14), transparent 70%),"
        + "linear-gradient(135deg, #3a1c6b 0%, #1a1747 45%, #0c1230 100%)';";

    /// <summary>Counts the runs of «Ver cómo queda», so a new one stops the one before.</summary>
    private int _demo;

    private bool _pageLoaded;

    /// <summary>The page is loaded and painted (for the tests).</summary>
    internal Task PageReady { get; private set; } = Task.CompletedTask;

    private void StartPreview(IWebBrowserFactory web)
    {
        PreviewTitle.Text = Textos.Transmision_Estilos_VistaPreviaCamara;
        PreviewSlot.IsVisible = true;
        PreviewElsewhere.IsVisible = false;
        PlayButton.IsVisible = true;
        Closed += (_, _) => _demo++;

        try
        {
            // A browser of the program takes addresses only: the page goes in a file.
            var folder = Path.Combine(Path.GetTempPath(), "EcclesiaCast");
            Directory.CreateDirectory(folder);
            var page = Path.Combine(folder, "vista-estilos.html");
            File.WriteAllText(page, OutputPage.Html);
            Preview.Factory = web;
            Preview.Address = new Uri(page).AbsoluteUri;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warning(ex, "No se pudo mostrar la vista previa de los estilos de la transmisión");
            return;
        }

        Opened += (_, _) => PageReady = WhenLoadedAsync();
    }

    /// <summary>Waits for the page to have its <c>paint</c>, then draws.</summary>
    private async Task WhenLoadedAsync()
    {
        try
        {
            // As long as the window is open: with a program at full screen a
            // modest notebook may take more than a few seconds to start a browser.
            for (var tries = 0; IsVisible; tries++)
            {
                if (Preview.Browser is { } browser
                    && await browser.RunScriptAsync("typeof paint") == "\"function\"") // no se traduce
                {
                    await browser.RunScriptAsync(FakeCamera);
                    _pageLoaded = true;
                    PushPreview();
                    return;
                }

                await Task.Delay(tries < 100 ? 100 : 500);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo mostrar la vista previa de los estilos de la transmisión");
        }
    }

    /// <summary>Draws the open style with the sample of its layer, or with a step of «Ver cómo queda».</summary>
    private void PushPreview(string? main = null, string? label = null)
    {
        if (!_pageLoaded || Preview.Browser is not { } browser)
            return;

        var script = _vm.PreviewScript(BackgroundAddress, main, label);
        _ = RunQuietlyAsync(() => browser.RunScriptAsync(script));
    }

    private static async Task RunQuietlyAsync(Func<Task<string>> run)
    {
        try
        {
            await run();
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo actualizar la vista previa de los estilos");
        }
    }

    /// <summary>The page comes from a file, so it loads the background from its file too.</summary>
    private static string? BackgroundAddress(BroadcastStyle style) =>
        style.Background == BroadcastBackground.File && File.Exists(style.BackgroundFile)
            ? new Uri(style.BackgroundFile).AbsoluteUri
            : null;

    private void PlayTransitions_Click(object? sender, RoutedEventArgs e) => _ = PlayTransitionsAsync();

    /// <summary>
    /// «Ver cómo queda»: on the preview, the words go, come in, change to the
    /// next text and go again, then the first text comes back and stays.
    /// </summary>
    private async Task PlayTransitionsAsync()
    {
        var run = ++_demo;
        foreach (var (main, label, wait) in _vm.DemoSteps())
        {
            if (run != _demo)
                return;

            PushPreview(main, label);
            if (wait > 0)
                await Task.Delay(wait);
        }
    }
}
