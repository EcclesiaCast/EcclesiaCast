using System.Text.RegularExpressions;
using System.Xml.Linq;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// What the screens of the Mac say (tanda 22a): no text that is seen there
/// names a key a Mac keyboard does not have, nor Windows, nor the Explorer.
/// The texts are written as WPF says them and shown through
/// <see cref="KeyNames"/>; this reads every screen and says what a Mac shows.
/// </summary>
public sealed partial class MacTextsTests
{
    /// <summary>Words that give a Windows computer away (and «PC», which a Mac is not called: batch 23).</summary>
    [GeneratedRegex(@"\bCtrl\b|\bSupr|\bF[1-4]\b|Windows|Explorador|PowerPoint|\bPC\b", RegexOptions.CultureInvariant)]
    private static partial Regex Forbidden();

    [GeneratedRegex(@"Keys '(?<text>(?:[^']|'')*)'", RegexOptions.Singleline)]
    private static partial Regex KeysText();

    private static readonly string[] Attributes =
        ["Text", "Content", "Header", "ToolTip", "ToolTip.Tip", "Tip", "Title", "AutomationProperties.Name", "ShortcutHint.Text", "Watermark"];

    /// <summary>
    /// The few texts that stay as they are, each with why. They are written
    /// as they are in the screen, not as a Mac shows them.
    /// </summary>
    private static readonly (string Contains, string Why)[] Stay =
    [
        // The button is only there where a window can be captured (Feature.WindowCapture): not on the Mac.
        ("Proyectar otra ventana de esta computadora (un PowerPoint", "«🖥 Ventana» de la barra de medios: no está en la Mac (HasWindowCapture)"),
        ("Cancelar PowerPoint", "sólo se ve mientras PowerPoint convierte una presentación, que en la Mac no pasa"),
        ("desde PowerPoint", "importa la letra leyendo el archivo .pptx: no hace falta el programa"),
        ("PowerPoint", "el nombre del origen de «Traer canciones», que lee el archivo"),
        ("La versión de Mac está en beta", "la ventana «Lo que todavía no está» compara con Windows a propósito"),
        ("Elegir con la ventana de Windows", "ventana de elegir otra ventana: no está en la Mac"),
        ("El selector de Windows", "ventana de elegir otra ventana: no está en la Mac"),
        ("Windows rodea la ventana elegida", "ventana de elegir otra ventana: no está en la Mac"),
    ];

    // The bare name of a program is an exception only when it is the whole text.
    private static bool Stays(string text, string exception) =>
        exception == "PowerPoint" ? text == exception : text.Contains(exception, StringComparison.Ordinal);

    [Fact]
    public void No_screen_of_the_Mac_says_Ctrl_Supr_Windows_the_Explorer_or_F1_to_F4()
    {
        var found = new List<string>();
        foreach (var (file, text) in TextsOfEveryScreen())
        {
            var mac = KeyNames.Text(PlatformSystem.Mac, text);
            if (Forbidden().IsMatch(mac) && !Stay.Any(s => Stays(text, s.Contains)))
                found.Add($"{file}: {text}");
        }

        Assert.True(found.Count == 0, "Textos de la Mac que nombran Windows:\n" + string.Join("\n", found));
    }

    [Fact]
    public void Every_exception_is_still_in_a_screen()
    {
        var all = TextsOfEveryScreen().Select(t => t.Text).ToList();

        Assert.All(Stay, s => Assert.Contains(all, text => Stays(text, s.Contains)));
        // Few and named.
        Assert.True(Stay.Length <= 8);
    }

    [Fact]
    public void The_scan_sees_the_texts_written_inside_the_extension()
    {
        var texts = TextsOfEveryScreen().Select(t => t.Text).ToList();

        Assert.Contains("Manda lo escrito a la pantalla, con el tema de las canciones (teclas Ctrl+Enter)", texts);
        Assert.Contains("Pantalla en negro (tecla F1): tapa todo (letra y fondo) sin apagar la salida.", texts);
        Assert.Contains("Black", texts);
    }

    /// <summary>Every text a screen writes: attributes and the inside of a TextBlock, as WPF's text when it goes through <c>Keys</c>.</summary>
    private static List<(string File, string Text)> TextsOfEveryScreen()
    {
        var desktop = Path.Combine(Root, "src", "EcclesiaCast.Desktop");
        var files = Directory.GetFiles(Path.Combine(desktop, "Views"), "*.axaml")
            .Concat(Directory.GetFiles(Path.Combine(desktop, "Controls"), "*.axaml"))
            .ToList();
        Assert.NotEmpty(files);

        var found = new List<(string, string)>();
        foreach (var file in files)
        {
            var name = Path.GetFileName(file);
            foreach (var element in XDocument.Load(file).Descendants().Where(e => e.Name.LocalName != "Setter"))
            {
                foreach (var attribute in element.Attributes().Where(a => Attributes.Contains(a.Name.LocalName)))
                    found.AddRange(TextsOf(attribute.Value).Select(t => (name, t)));

                if (!element.HasElements && element.Name.LocalName is "TextBlock" or "Run" && element.Value.Trim().Length > 0)
                    found.Add((name, string.Join(' ', element.Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))));
            }
        }

        return found;
    }

    /// <summary>The words an attribute says: its Keys texts, or the text itself when it is not a binding.</summary>
    private static IEnumerable<string> TextsOf(string value)
    {
        var keys = KeysText().Matches(value);
        if (keys.Count > 0)
            return keys.Select(m => m.Groups["text"].Value.Replace("''", "'"));

        // A text of the program, by its key: what it says in Spanish.
        if (value.StartsWith("{t:T ", StringComparison.Ordinal))
            return [TextLookup.Get(value[5..^1].Trim())];

        return value.StartsWith('{') ? [] : [string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))];
    }

    private static string Root
    {
        get
        {
            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "EcclesiaCast.slnx")))
                folder = folder.Parent;
            return folder!.FullName;
        }
    }
}
