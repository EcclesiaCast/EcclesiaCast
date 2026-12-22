using System.Text.RegularExpressions;
using System.Xml.Linq;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Tanda 28n-bis: what WPF's song designer says and does in its slide list
/// (SongDesignerWindow.SlideList.cs) and in its «Versículos» tab
/// (SongDesignerWindow.Verses.cs) — menus, keys, drag, texts — is what the
/// Mac's says and does. WPF keeps that in its code-behind (rule 11: not
/// moved), so this reads its files, as <see cref="SermonDesignParityTests"/>
/// does, and a change on one side only fails.
/// </summary>
public sealed class SongDesignerListParityTests
{
    private static readonly string List = Wpf("SongDesignerWindow.SlideList.cs");

    /// <summary>The «Versículos» code with its joined literals made one («"a " + "b"» → «"a b"»).</summary>
    private static readonly string Verses = Regex.Replace(
        Wpf("SongDesignerWindow.Verses.cs").Replace("\r\n", "\n"), "\"\\s*\\+\\s*\\$?\"", string.Empty);

    private static readonly string MacList = File.ReadAllText(MacPath("SongDesignerWindow.SlideList.cs"));

    private static readonly XName WpfName = "{http://schemas.microsoft.com/winfx/2006/xaml}Name";

    [Fact]
    public void The_menu_of_the_list_has_WPFs_rows_in_WPFs_order()
    {
        Assert.Contains("Header = new TextBlock { Text = \"Duplicar\" }", List, StringComparison.Ordinal);
        Assert.Contains("Header = new TextBlock { Text = \"Eliminar\" }, InputGestureText = \"Supr\"", List, StringComparison.Ordinal);
        Assert.Equal("Duplicar", Textos.DisenoCancion_Lista_Duplicar);
        Assert.Equal("Eliminar", Textos.DisenoCancion_Lista_Eliminar);
        Assert.Equal("Supr", Textos.DisenoCancion_Lista_EliminarTecla);

        // Order: Duplicar, Eliminar, then (a sermon only) the format after a line.
        var duplicate = List.IndexOf("\"Duplicar\"", StringComparison.Ordinal);
        var delete = List.IndexOf("\"Eliminar\"", StringComparison.Ordinal);
        var sermon = List.IndexOf("if (_song.IsSermon)", delete, StringComparison.Ordinal);
        var line = List.IndexOf("menu.Items.Add(new Separator());", sermon, StringComparison.Ordinal);
        var format = List.IndexOf("AddFormatItems(menu);", line, StringComparison.Ordinal);
        Assert.True(0 < duplicate && duplicate < delete && delete < sermon && sermon < line && line < format);

        // The format rows: copy, paste, paste on all of the kind.
        var copy = Verses.IndexOf("Copiar formato de «{label}»", StringComparison.Ordinal);
        var paste = Verses.IndexOf("Pegar formato de «{kind}»", copy, StringComparison.Ordinal);
        var all = Verses.IndexOf("Pegar formato en todas las de «{kind}»", paste, StringComparison.Ordinal);
        Assert.True(0 < copy && copy < paste && paste < all);
        Assert.Contains(
            $"Text = kind is null ? \"{Textos.Diapositivas_Sermon_PegarFormato}\" "
            + $": fits ? $\"{Textos.Diapositivas_Sermon_PegarFormatoDe.Replace("{0}", "{kind}")}\" "
            + $": $\"{Textos.Diapositivas_Sermon_PegarFormatoEsDe.Replace("{0}", "{kind}")}\"",
            Verses, StringComparison.Ordinal);
        Assert.Contains($"$\"{Textos.DisenoCancion_Lista_CopiarFormatoDe.Replace("{0}", "{label}")}\"", Verses, StringComparison.Ordinal);
        Assert.Contains($"$\"{Textos.Diapositivas_Sermon_PegarFormatoEnTodas.Replace("{0}", "{kind}")}\"", Verses, StringComparison.Ordinal);
        Assert.Contains("IsEnabled = fits,", Verses, StringComparison.Ordinal);
        Assert.Contains("if (kind is not null)", Verses, StringComparison.Ordinal); // «en todas» only with something copied
    }

    [Fact]
    public void The_Macs_menu_says_the_same_in_the_same_order()
    {
        var song = new EcclesiaCast.Core.Songs.Song
        {
            Title = "Mensaje", IsSermon = true,
            Sections = [EcclesiaCast.Core.Songs.SermonSlides.Create(EcclesiaCast.Core.Songs.SermonFormat.Title, "#FFFFFF", "X")],
        };
        var vm = new SongDesignerViewModel(song, new EcclesiaCast.Core.Themes.SlideTheme(), new FakeColorPicker(), SampleFonts.Two());
        SlideFormatClipboard.Copy("Título", null);

        var rows = vm.SlideListMenu(0, () => { }, () => { }, () => { }, _ => { });

        Assert.Equal(
            ["Duplicar", "Eliminar", string.Empty, "Copiar formato de «Título»", "Pegar formato de «Título»",
                "Pegar formato en todas las de «Título»"],
            rows.Select(r => r.Header));
        Assert.Equal(MenuRowKind.Separator, rows[2].Kind);
        Assert.Equal("Supr", rows[1].Gesture);
        Assert.True(rows[4].IsEnabled);
    }

    [Fact]
    public void The_keys_and_the_drag_are_those_of_WPF()
    {
        // Supr alone, not held down, not while writing, on a slide of the list.
        Assert.Contains(
            "e.Key != Key.Delete || Keyboard.Modifiers != ModifierKeys.None || e.IsRepeat || _editing",
            List, StringComparison.Ordinal);
        Assert.Contains("e.OriginalSource is not ListBoxItem || Selected < 0", List, StringComparison.Ordinal);
        Assert.Contains("DeleteSlide(Selected);", List, StringComparison.Ordinal);
        Assert.Contains("Key.Delete && e.KeyModifiers == KeyModifiers.None", MacList, StringComparison.Ordinal);
        Assert.Contains("RemoveKey.IsCommandBackspace(e)", MacList, StringComparison.Ordinal); // ⌘ + borrar: the Mac's Supr
        Assert.Contains("e.Source is not ListBoxItem || Selected < 0", MacList, StringComparison.Ordinal);

        // A press becomes a drag at twice the system's distance, 4 + 4 on Windows.
        Assert.Contains("Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance * 2", List, StringComparison.Ordinal);
        Assert.Equal(2 * 4, PlaylistGestures.DragDistance);
        Assert.Contains("PlaylistGestures.IsDrag(moved.X, moved.Y)", MacList, StringComparison.Ordinal);

        // The gap: before the slide whose upper half is under the pointer, after it on its lower half, after the last on empty space.
        Assert.Contains("after = e.GetPosition(hovered).Y > hovered.ActualHeight / 2;", List, StringComparison.Ordinal);
        Assert.Contains("var after = true;", List, StringComparison.Ordinal);
        Assert.Contains("PlaylistGestures.DropPoint(RowPlaces(), e.GetPosition(SlidesList).Y)", MacList, StringComparison.Ordinal);
        var rows = new (double Top, double Height)?[] { (0, 100), (100, 100), (200, 100) };
        Assert.Equal((0, 0), PlaylistGestures.DropPoint(rows, 49));
        Assert.Equal((1, 100), PlaylistGestures.DropPoint(rows, 51));
        Assert.Equal((3, 300), PlaylistGestures.DropPoint(rows, 290));
        Assert.Equal((3, 300), PlaylistGestures.DropPoint(rows, 400));

        // Where it lands, and the line that shows it (3 thick).
        Assert.Contains("SlidePlaces.MoveTarget(_working.Count, drag.From, gap.Index)", List, StringComparison.Ordinal);
        Assert.Contains("SlidePlaces.MoveTarget(_thumbs.Count, drag.From, gap.Index)", MacList, StringComparison.Ordinal);
        Assert.Contains("Pen _pen = new(brush, 3);", List, StringComparison.Ordinal);

        // Near the edge the list scrolls as WPF's designer list (30 from the edge, 10 a move), not as the slide grid.
        Assert.Contains("const double edge = 30;", List, StringComparison.Ordinal);
        Assert.Contains("scroll.VerticalOffset - 10", List, StringComparison.Ordinal);
        Assert.Contains("scroll.VerticalOffset + 10", List, StringComparison.Ordinal);
        Assert.Contains("SlideGestures.DesignerListScrollEdge, SlideGestures.DesignerListScrollStep", MacList, StringComparison.Ordinal);
        Assert.Equal(-10, SlideGestures.EdgeScroll(29, 400, SlideGestures.DesignerListScrollEdge, SlideGestures.DesignerListScrollStep));
        Assert.Equal(0, SlideGestures.EdgeScroll(31, 400, SlideGestures.DesignerListScrollEdge, SlideGestures.DesignerListScrollStep));
        Assert.Equal(10, SlideGestures.EdgeScroll(371, 400, SlideGestures.DesignerListScrollEdge, SlideGestures.DesignerListScrollStep));
        Assert.Equal(3, PlaylistGestures.DropLineHeight);
    }

    [Fact]
    public void What_the_verses_code_says_is_what_the_Mac_says()
    {
        // The question that adds a passage, and the one that edits it.
        Assert.Contains($"look.AskVerses!(\"{Textos.Sermones_Versiculos_Titulo}\", \"{Textos.Sermones_Versiculos_Pasaje}\"", Verses, StringComparison.Ordinal);
        var edit = string.Format(Textos.DisenoCancion_Versiculos_EditarMensaje, "{passage.Reference}", "{passage.BookName}",
            "{passage.Chapter}", "{Math.Max(1, passage.First - 2)}", "{passage.Last + 2}");
        Assert.Contains($"look.AskVerses!(\"{Textos.DisenoCancion_Versiculos_EditarTitulo}\",\n            $\"{edit}\"", Verses, StringComparison.Ordinal);
        Assert.Contains(string.Format(Textos.DisenoCancion_Versiculos_OtroCapitulo, "{asked.Passage}"), Verses, StringComparison.Ordinal);
        Assert.Contains($"\"{Textos.DisenoCancion_Versiculos_EditarTitulo}\");", Verses, StringComparison.Ordinal);
        Assert.Contains(string.Format(Textos.DisenoCancion_Versiculos_SinMas, "{passage.BookName}", "{passage.Chapter}"), Verses, StringComparison.Ordinal);
        Assert.Contains($"\"{Textos.DisenoCancion_Versiculos_ExtenderTitulo}\");", Verses, StringComparison.Ordinal);

        // The lines of the list.
        Assert.Contains($"\"{Textos.DisenoCancion_Versiculos_SinPasaje}\"", Verses, StringComparison.Ordinal);
        Assert.Contains($"\"{Textos.DisenoCancion_Versiculos_SinVersiculos}\"", Verses, StringComparison.Ordinal);
        Assert.Contains($"passage.Look == VerseLook.Bible ? \"{Textos.DisenoCancion_Versiculos_LookBiblia}\" : \"{Textos.DisenoCancion_Versiculos_LookSermon}\"", Verses, StringComparison.Ordinal);
        Assert.Contains("$\"{passage.Reference}{versions}  ·  {look}\"", Verses, StringComparison.Ordinal);
        Assert.Contains("var versions = passage.Versions.Length > 0 ? $\"  ·  {passage.Versions}\" : string.Empty;", Verses, StringComparison.Ordinal);
        Assert.Contains("text.Length > 46", Verses, StringComparison.Ordinal);
        Assert.Contains($"AddPassageButton.ToolTip = \"{Textos.DisenoCancion_Versiculos_SinBiblia}\";", Verses, StringComparison.Ordinal);

        // Which buttons work for what.
        Assert.Contains("ChangePassageButton.IsEnabled = has && bible;", Verses, StringComparison.Ordinal);
        Assert.Contains("OneBeforeButton.IsEnabled = has && bible;", Verses, StringComparison.Ordinal);
        Assert.Contains("OneAfterButton.IsEnabled = has && bible;", Verses, StringComparison.Ordinal);
        Assert.Contains("SermonLookRadio.IsEnabled = has;", Verses, StringComparison.Ordinal);
        Assert.Contains("BibleLookRadio.IsEnabled = has && _look?.BibleTheme is not null;", Verses, StringComparison.Ordinal);
        Assert.Contains("RemoveVersesButton.IsEnabled = has;", Verses, StringComparison.Ordinal);
    }

    [Fact]
    public void The_verses_tab_has_the_same_controls_in_the_same_order_saying_the_same()
    {
        var wpf = Panel(XDocument.Load(WpfPath("SongDesignerWindow.xaml")), WpfName);
        var mac = Panel(XDocument.Load(MacPath("SongDesignerWindow.axaml")), "Name");

        Assert.Equal(wpf, mac);
        Assert.Contains(wpf, w => w.StartsWith("AddPassageButton | Agregar pasaje…", StringComparison.Ordinal));
        Assert.Equal(9, wpf.Count);
    }

    [Fact]
    public void The_question_has_the_same_fields_and_says_the_same()
    {
        var wpfWindow = XDocument.Load(WpfPath("VersesPromptWindow.xaml"));
        var macWindow = XDocument.Load(MacPath("VersesPromptWindow.axaml"));

        Assert.Equal(Said(wpfWindow), Said(macWindow));
        var code = File.ReadAllText(WpfPath("VersesPromptWindow.xaml.cs"));
        Assert.Contains($"\"{Textos.Versiculos_Pregunta_Escribi}\"", code, StringComparison.Ordinal);
        Assert.Contains($"NoSecond = \"{Textos.Versiculos_Pregunta_Ninguna}\"", code, StringComparison.Ordinal);

        // The same fields in the same order, with the same limits.
        string[] fields = ["PerSlideField", "SermonLookRadio", "BibleLookRadio", "VersionCombo", "SecondCombo"];
        Assert.Equal(fields, NamesIn(wpfWindow, WpfName, fields));
        Assert.Equal(fields, NamesIn(macWindow, "Name", fields));
        Assert.Equal(Limits(wpfWindow, WpfName), Limits(macWindow, "Name"));
        Assert.Equal("Minimum=1 Maximum=10 Step=1 Decimals=0 Value=1", Limits(macWindow, "Name"));
    }

    // ── Lo que dicen ─────────────────────────────────────────────

    private static readonly string[] PanelNames =
    [
        "VersesSectionPill", "AddPassageButton", "RemoveVersesButton", "ChangePassageButton", "OneBeforeButton",
        "OneAfterButton", "SermonLookRadio", "BibleLookRadio", "VersesList",
    ];

    /// <summary>The named controls of the tab, in order, each with what it says (its words, then its help).</summary>
    private static List<string> Panel(XDocument document, XName name) =>
        document.Descendants()
            .Where(e => e.Attribute(name) is { } n && PanelNames.Contains(n.Value))
            .Select(e => $"{e.Attribute(name)!.Value} | {string.Join(" | ", Words(e))}")
            .ToList();

    /// <summary>Its words and its help: a sign in front of the words (➕, ✏, 🗑) is the screen's own drawing, not text.</summary>
    private static IEnumerable<string> Words(XElement element)
    {
        var own = new[] { "Content", "Text" }.Select(a => element.Attribute(a)?.Value)
            .Concat(element.Descendants().Where(d => d.Name.LocalName is "Run" or "TextBlock")
                .Select(d => d.Attribute("Classes")?.Value == "sign" ? null : d.Attribute("Text")?.Value))
            .Where(v => v is not null)
            .Select(v => KeysText.Unwrap(v!))
            .Select(v => Regex.Replace(v, @"^[^\p{L}＋\d{]+", string.Empty).Trim())
            .Where(v => v.Length > 0);
        var help = new[] { "ToolTip", "ToolTip.Tip" }.Select(a => element.Attribute(a)?.Value)
            .Where(v => v is not null).Select(v => KeysText.Unwrap(v!));
        return own.Concat(help);
    }

    /// <summary>The texts of a window, in order.</summary>
    private static List<string> Said(XDocument document) =>
        document.Descendants()
            .Where(e => e.Name.LocalName != "Setter")
            .SelectMany(e => e.Attributes())
            .Where(a => a.Name.LocalName is "Text" or "Content" or "ToolTip" or "ToolTip.Tip" or "Title")
            .Select(a => KeysText.Unwrap(a.Value))
            .Where(t => t.Any(char.IsLetter) && !t.StartsWith('{'))
            .ToList();

    private static List<string> NamesIn(XDocument document, XName name, string[] wanted) =>
        document.Descendants().Select(e => (string?)e.Attribute(name)).Where(n => n is not null && wanted.Contains(n))
            .Select(n => n!).ToList();

    /// <summary>The limits of the field of «versículos por diapositiva».</summary>
    private static string Limits(XDocument document, XName name)
    {
        var field = document.Descendants().First(e => (string?)e.Attribute(name) == "PerSlideField");
        return string.Join(" ", new[] { "Minimum", "Maximum", "Step", "Decimals", "Value" }
            .Select(a => $"{a}={field.Attribute(a)?.Value}"));
    }

    private static string Wpf(string file) => File.ReadAllText(WpfPath(file));

    private static string WpfPath(string file) => Path.Combine(Root, "src", "EcclesiaCast.App", "Views", file);

    private static string MacPath(string file) => Path.Combine(Root, "src", "EcclesiaCast.Desktop", "Views", file);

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
