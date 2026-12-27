using System.Text.RegularExpressions;
using System.Xml.Linq;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.Tests;

[Collection("language")]
public partial class PluralTests
{
    [Fact]
    public void The_word_goes_with_the_number()
    {
        try
        {
            UiLanguage.Apply("en");
            Assert.Equal("1 verse. Click a slide to project.", Plural.Format(Textos.Biblia_Versiculos_SinPreview, 1));
            Assert.Equal("3 verses. Click a slide to project.", Plural.Format(Textos.Biblia_Versiculos_SinPreview, 3));
            Assert.Contains("1 song in 2 libraries", Plural.Format(Textos.Canciones_Traer_Encontre, 1, 2, "Holyrics"));
        }
        finally
        {
            UiLanguage.Apply("es");
        }

        Assert.Equal("1 versículo(s). Clic en una diapositiva para proyectar.", Plural.Format(Textos.Biblia_Versiculos_SinPreview, 1));
    }

    [GeneratedRegex(@"\{\d+:[^{}]*\|[^{}]*\}")]
    private static partial Regex Gap();

    /// <summary>string.Format would write rubbish in such a gap: the text has to go through Plural.</summary>
    [Fact]
    public void Every_text_with_two_words_is_formatted_with_Plural()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "EcclesiaCast.slnx")))
            folder = folder.Parent;
        var src = Path.Combine(folder!.FullName, "src");

        var keys = Directory.GetFiles(Path.Combine(src, "EcclesiaCast.Presentation", "Strings"), "Textos*.resx")
            .SelectMany(f => XDocument.Load(f).Root!.Elements("data"))
            .Where(d => Gap().IsMatch(d.Element("value")!.Value))
            .Select(d => d.Attribute("name")!.Value.Replace('.', '_'))
            .ToHashSet();
        Assert.NotEmpty(keys);

        var wrong = Directory.GetDirectories(src)
            .Where(d => Path.GetFileName(d).Contains(".Desktop", StringComparison.Ordinal) || d.EndsWith(".Presentation", StringComparison.Ordinal))
            .SelectMany(d => Directory.GetFiles(d, "*.*", SearchOption.AllDirectories))
            .Where(f => (f.EndsWith(".cs", StringComparison.Ordinal) || f.EndsWith(".axaml", StringComparison.Ordinal))
                && !f.EndsWith("Designer.cs", StringComparison.Ordinal)
                && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .SelectMany(f => File.ReadLines(f).Select(line => (File: Path.GetFileName(f), Line: line)))
            .Where(l => keys.Any(k => Regex.IsMatch(l.Line, $@"\b{k}\b")) && !l.Line.Contains("Plural.Format(", StringComparison.Ordinal))
            .Select(l => $"{l.File}: {l.Line.Trim()}")
            .ToList();

        Assert.Empty(wrong);
    }
}
