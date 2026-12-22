using System.Xml.Linq;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Tanda 28n: WPF's gallery of looks keeps its logic in its code-behind
/// (LookGalleryWindow.xaml.cs, not moved: rule 11); the Mac's is
/// <c>LookGalleryModel</c>. This reads WPF's files so a text or a rule
/// changed on one side only fails: what each button and note says, the
/// headings, what each kind of card does, and the texts of both windows.
/// </summary>
public sealed class LookGalleryParityTests
{
    private static readonly string Code = File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.App", "Views", "LookGalleryWindow.xaml.cs"));

    /// <summary>Each text the model takes from Textos.resx is written so in WPF's code.</summary>
    [Theory]
    [InlineData(nameof(Textos.Galeria_Disenos))]
    [InlineData(nameof(Textos.Galeria_TemasYPlantillas))]
    [InlineData(nameof(Textos.Galeria_PasaElMouse))]
    [InlineData(nameof(Textos.Galeria_OtrasSermon))]
    [InlineData(nameof(Textos.Galeria_OtrasCancion))]
    [InlineData(nameof(Textos.Galeria_RetocarDisenoAyuda))]
    [InlineData(nameof(Textos.Galeria_RetocarLetraAyuda))]
    [InlineData(nameof(Textos.Galeria_ComoEstaba))]
    [InlineData(nameof(Textos.Galeria_YaEstaPuesto))]
    [InlineData(nameof(Textos.Galeria_EsElQueTiene))]
    [InlineData(nameof(Textos.Galeria_SeVeEnElEditor))]
    [InlineData(nameof(Textos.Galeria_Pasa_TemaPrincipal))]
    [InlineData(nameof(Textos.Galeria_Pasa_Tema))]
    [InlineData(nameof(Textos.Galeria_Pasa_Plantilla))]
    [InlineData(nameof(Textos.Galeria_Pasa_Diseno))]
    [InlineData(nameof(Textos.Galeria_Pasa_ComoEstaba))]
    [InlineData(nameof(Textos.Galeria_RenombrarTitulo))]
    [InlineData(nameof(Textos.Galeria_NombreNuevo))]
    [InlineData(nameof(Textos.Galeria_BorrarTitulo))]
    public void The_texts_of_the_code_are_those_of_WPF(string key)
    {
        var text = Spanish(key);
        Assert.Contains($"\"{text}\"", Code, StringComparison.Ordinal);
    }

    [Fact]
    public void The_texts_with_a_name_are_those_of_WPF()
    {
        Assert.Contains("\"✏ Retocar el diseño…\"", Code, StringComparison.Ordinal);
        Assert.Equal("Retocar el diseño…", Spanish(nameof(Textos.Galeria_RetocarDiseno)));
        Assert.Contains("$\"{Slide.Label} (ejemplo)\"", Code, StringComparison.Ordinal);
        Assert.Equal("X (ejemplo)", string.Format(Textos.Galeria_Ejemplo, "X"));
        Assert.Contains("$\"Usar «{card.Name}»\"", Code, StringComparison.Ordinal);
        Assert.Equal("Usar «X»", string.Format(Textos.Galeria_Usar, "X"));
        Assert.Contains("$\"Ya tenés un diseño que se llama «{prompt.Value}». Elegí otro nombre.\"", Code, StringComparison.Ordinal);
        Assert.Equal("Ya tenés un diseño que se llama «X». Elegí otro nombre.", string.Format(Textos.Galeria_NombreTomado, "X"));
        Assert.Contains(
            "$\"¿Borrar el diseño «{choice.Name}» de la galería?\\n\\nLos sermones que ya lo tienen puesto lo conservan.\"",
            Code, StringComparison.Ordinal);
        Assert.Equal("¿Borrar el diseño «X» de la galería?\n\nLos sermones que ya lo tienen puesto lo conservan.",
            string.Format(Textos.Galeria_BorrarPregunta, "X").Replace("\r\n", "\n"));
    }

    [Fact]
    public void What_each_kind_of_card_does_is_that_of_WPF()
    {
        Assert.Contains("LookKind.MainTheme => \"La canción vuelve a seguir el tema principal.\"", Code, StringComparison.Ordinal);
        Assert.Contains("LookKind.SharedTheme => \"La canción usa ese tema y sigue sus cambios.\"", Code, StringComparison.Ordinal);
        Assert.Contains("LookKind.Preset => \"Pasa a ser el tema propio", Code, StringComparison.Ordinal);
        Assert.Contains("LookKind.Design or LookKind.OwnDesign => \"Se guarda enseguida", Code, StringComparison.Ordinal);
        Assert.Contains("_ => \"Vuelve a como estaba.\"", Code, StringComparison.Ordinal);
        // «Usar» does something only on a card that is not on, or that «Sin fondo» changed.
        Assert.Contains("var putNow = card.IsOn && !ChangedHere(card);", Code, StringComparison.Ordinal);
        Assert.Contains("private bool ChangedHere(Card card) => !_choices.Contains(card.Choice);", Code, StringComparison.Ordinal);
        Assert.Contains("_cards.FirstOrDefault(c => c.IsOn) ?? _cards.FirstOrDefault()", Code, StringComparison.Ordinal);
        Assert.Contains("_samples.Count > 1 ? Visibility.Visible : Visibility.Collapsed", Code, StringComparison.Ordinal);
        Assert.Contains("_hovered is null && card.Choice.Kind == LookKind.OwnDesign", Code, StringComparison.Ordinal);
    }

    /// <summary>
    /// The texts written in WPF's window are in the Mac's (the signs ✏ and 🗑
    /// the Mac draws apart, as in the other windows; the grouping of WPF has
    /// no text of its own).
    /// </summary>
    [Fact]
    public void The_two_windows_say_the_same()
    {
        var wpf = Said(Path.Combine(Root, "src", "EcclesiaCast.App", "Views", "LookGalleryWindow.xaml"));
        var mac = Said(Path.Combine(Root, "src", "EcclesiaCast.Desktop", "Views", "LookGalleryWindow.axaml")).ToHashSet();

        var missing = wpf
            .Select(t => t.StartsWith("✏ ", StringComparison.Ordinal) || t.StartsWith("🗑 ", StringComparison.Ordinal)
                || t.StartsWith("✎ ", StringComparison.Ordinal) ? t[(t.IndexOf(' ') + 1)..] : t)
            .Where(t => !mac.Contains(t))
            .ToList();
        Assert.True(missing.Count == 0, "Faltan en la Mac:\n" + string.Join("\n", missing));
    }

    private static List<string> Said(string path) =>
        XDocument.Load(path).Descendants()
            .Where(e => e.Name.LocalName != "Setter")
            .SelectMany(e => e.Attributes())
            .Where(a => a.Name.LocalName is "Text" or "Content" or "ToolTip" or "ToolTip.Tip" or "Title")
            .Select(a => KeysText.Unwrap(a.Value))
            .Where(t => t.Any(char.IsLetter) && !t.StartsWith('{'))
            .ToList();

    private static string Spanish(string property) => KeysText.Spanish(property.Replace('_', '.'));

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
