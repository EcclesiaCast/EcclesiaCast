using System.Text.RegularExpressions;

namespace EcclesiaCast.Core.Tests.Remote;

/// <summary>
/// La pestaña TRANSMISIÓN y la Multivista cargan la página «/salida» dentro del
/// WebView2 del programa. Esa parte es WPF y no se puede probar desde acá, así
/// que estas pruebas cuidan, leyendo los archivos, las dos cosas que ya fallaron:
/// la página no preguntaba nada dentro del programa (veía «window.chrome.webview»
/// y creía ser la vista previa del editor), y el botón ⧉ faltaba con los
/// recuadros separados.
/// </summary>
public class EmbeddedBroadcastViewTests
{
    private static string Source(params string[] relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "EcclesiaCast.slnx")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine([dir.FullName, .. relative]));
    }

    [Fact]
    public void The_stream_page_polls_inside_the_program_own_browser()
    {
        var page = Source("src", "EcclesiaCast.Presentation", "Remote", "OutputPage.cs");

        // Lo que decide si pregunta no puede ser la presencia de window.chrome.webview:
        // existe también en la pestaña TRANSMISIÓN y en la Multivista.
        Assert.DoesNotContain("chrome.webview)) poll", page);
        Assert.Matches(new Regex(@"if \(/\^https\?:\$/\.test\(location\.protocol\)\) poll\(\);"), page);
    }

    [Fact]
    public void The_style_editor_preview_still_paints_itself_without_polling()
    {
        // El editor carga la página con NavigateToString (about:blank): no tiene a quién preguntar.
        var editor = Source("src", "EcclesiaCast.App", "Views", "BroadcastStyleWindow.xaml.cs");
        Assert.Contains("NavigateToString(OutputPage.Html)", editor);
    }

    [Fact]
    public void The_multiview_button_is_there_with_the_boxes_joined_and_with_them_split()
    {
        var xaml = Source("src", "EcclesiaCast.App", "MainWindow.xaml");

        // Uno en las pestañas (juntos) y otro junto al selector del PREVIEW (separados).
        var buttons = Regex.Matches(xaml, "AutomationProperties.Name=\"Multivista\"").Count;
        Assert.Equal(2, buttons);
    }

    [Fact]
    public void The_stream_page_sizes_everything_in_its_frame_not_in_the_window()
    {
        // Tanda T: con la transmisión vertical la página dibuja un marco 9:16. Un «vh»
        // o «vw» suelto mediría la ventana de OBS y no el marco: todo va en --u, --fw y --fh.
        var page = Source("src", "EcclesiaCast.Presentation", "Remote", "OutputPage.cs");
        var html = page[page.IndexOf("<style>", StringComparison.Ordinal)..];
        var loose = Regex.Matches(html, @"\d(vh|vw)\b|'vh|'vw|vh'|vw'")
            .Select(m => m.Value)
            .ToList();

        // Lo único permitido: los valores por defecto de las variables (la página horizontal de siempre).
        Assert.Contains(":root { --u: 1vh; --fw: 1vw; --fh: 1vh; }", html);
        Assert.Equal(["1vh", "1vw", "1vh"], loose);
        Assert.Contains("setVertical(s.vertical)", html);
    }
}
