using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// «Textos sueltos» (docs/plan-idiomas.md, section 3): no new text for people
/// written by hand in Desktop or Presentation; they go to Textos.resx
/// (docs/plan-mac-reglas.md, rule 14). The files that still have some are in
/// textos-sueltos.txt, with how many lines; the list only goes down, batch by
/// batch (I2 to I6). Run with ECCLESIACAST_REGENERAR_TEXTOS=1 to write it
/// again once texts have been taken out.
///
/// What counts, line by line (an estimate, as in the plan): in a .axaml, a
/// Text, Content, Header, Title, Watermark, tip or name for VoiceOver written
/// there or inside {controls:Keys '…'}, and the letters inside a TextBlock or
/// Run; in a .cs, a string with words in it (a space between letters, or an
/// accent), leaving out comments, the log, exceptions and lines that end in
/// «// no se traduce» (names of languages, letters of the pseudo-language…).
/// </summary>
public sealed partial class LooseTextTests
{
    private static string ListPath => Path.Combine(TextFileTests.Root, "tests", "EcclesiaCast.Desktop.Tests", "textos-sueltos.txt");

    private static readonly string[] Says =
        ["Text", "Content", "Header", "Title", "Watermark", "PlaceholderText", "ToolTip.Tip", "AutomationProperties.Name"];

    [GeneratedRegex(@"^\{\w+:Keys ")]
    private static partial Regex KeysWritten();

    [GeneratedRegex(@"(?<!')""(?:[^""\\\r\n]|\\.)*""")]
    private static partial Regex Literal();

    [GeneratedRegex(@"\p{L}{3,}")]
    private static partial Regex Word();

    [GeneratedRegex(@"\p{L}[ \t]+\p{L}")]
    private static partial Regex TwoWords();

    private static readonly string[] NotForPeople =
    [
        "Log.", "_log.", "Logger", "throw new", "Debug.", "Trace.", "[GeneratedRegex", "// no se traduce",
    ];

    internal static int CountAxaml(string path)
    {
        var lines = new HashSet<int>();
        foreach (var element in XDocument.Load(path, LoadOptions.SetLineInfo).Descendants())
        {
            // A style puts its text in Value, under the property it names.
            if (element.Name.LocalName == "Setter")
            {
                if (element.Attribute("Property")?.Value is { } property && Says.Contains(property)
                    && element.Attribute("Value") is { } put && !put.Value.StartsWith('{') && put.Value.Any(char.IsLetter))
                    lines.Add(((System.Xml.IXmlLineInfo)put).LineNumber);
                continue;
            }

            foreach (var attribute in element.Attributes().Where(a => Says.Contains(a.Name.LocalName)))
            {
                var value = attribute.Value;
                if ((!value.StartsWith('{') || KeysWritten().IsMatch(value)) && value.Any(char.IsLetter))
                    lines.Add(((System.Xml.IXmlLineInfo)attribute).LineNumber);
            }

            if (!element.HasElements && element.Name.LocalName is "TextBlock" or "Run" && element.Value.Any(char.IsLetter))
                lines.Add(((System.Xml.IXmlLineInfo)element).LineNumber);
        }
        return lines.Count;
    }

    internal static int CountCode(string path)
    {
        var count = 0;
        foreach (var raw in File.ReadLines(path))
        {
            var line = raw.Trim();
            if (line.StartsWith("//") || line.StartsWith("/*") || line.StartsWith('*'))
                continue;
            if (NotForPeople.Any(line.Contains))
                continue;

            if (Literal().Matches(line).Any(m => IsText(m.Value[1..^1])))
                count++;
        }
        return count;
    }

    private static bool IsText(string literal) =>
        Word().IsMatch(literal)
        && !literal.Contains("://")
        && (TwoWords().IsMatch(literal) || literal.Any(c => c > 127 && char.IsLetter(c)));

    /// <summary>Each file of Desktop and Presentation with texts by hand, and how many lines.</summary>
    internal static SortedDictionary<string, int> Count()
    {
        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var project in new[] { "EcclesiaCast.Desktop", "EcclesiaCast.Presentation" })
        {
            var folder = Path.Combine(TextFileTests.Root, "src", project);
            foreach (var file in Directory.EnumerateFiles(folder, "*.*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(TextFileTests.Root, file).Replace('\\', '/');
                if (relative.Contains("/obj/") || relative.Contains("/bin/"))
                    continue;

                var lines = Path.GetExtension(file) switch
                {
                    ".axaml" => CountAxaml(file),
                    ".cs" => CountCode(file),
                    _ => 0,
                };
                if (lines > 0)
                    counts[relative] = lines;
            }
        }
        return counts;
    }

    private static Dictionary<string, int> ReadList() =>
        File.Exists(ListPath)
            ? File.ReadLines(ListPath)
                .Where(l => l.Length > 0 && !l.StartsWith('#'))
                .Select(l => l.Split('\t'))
                .ToDictionary(p => p[1], p => int.Parse(p[0]))
            : [];

    private static string ListText(SortedDictionary<string, int> counts)
    {
        var text = new StringBuilder();
        text.Append("# Texts for people still written by hand in Desktop and Presentation, per file\n");
        text.Append("# (LooseTextTests). This list only goes down: a new text goes to\n");
        text.Append("# src/EcclesiaCast.Presentation/Strings/Textos.resx. After taking texts out,\n");
        text.Append("# run the tests with ECCLESIACAST_REGENERAR_TEXTOS=1 to write it again.\n");
        text.Append($"# Total: {counts.Values.Sum()} lines in {counts.Count} files.\n");
        foreach (var (file, lines) in counts)
            text.Append($"{lines}\t{file}\n");
        return text.ToString();
    }

    [Fact]
    public void No_text_for_people_is_written_by_hand_in_desktop_or_presentation()
    {
        var counts = Count();
        var allowed = ReadList();

        var more = counts
            .Where(c => c.Value > allowed.GetValueOrDefault(c.Key))
            .Select(c => $"{c.Key}: {c.Value} (la lista permite {allowed.GetValueOrDefault(c.Key)})")
            .ToList();
        var fewer = allowed
            .Where(a => a.Value > counts.GetValueOrDefault(a.Key))
            .Select(a => $"{a.Key}: {counts.GetValueOrDefault(a.Key)} (la lista dice {a.Value})")
            .ToList();
        if (more.Count + fewer.Count == 0)
            return;

        // New texts by hand are never written into the list; only the first
        // list, made from what there was, starts with them.
        if (Regenerate && (more.Count == 0 || !File.Exists(ListPath)))
        {
            File.WriteAllText(ListPath, ListText(counts), new UTF8Encoding(false));
            return;
        }

        Assert.Fail(
            (more.Count > 0
                ? "Textos escritos a mano nuevos: van en Textos.resx ({t:T …} en la pantalla, Textos.… en el código).\n"
                  + string.Join("\n", more) + "\n"
                : "")
            + (fewer.Count > 0
                ? "Se sacaron textos: correr las pruebas con ECCLESIACAST_REGENERAR_TEXTOS=1 para achicar la lista.\n"
                  + string.Join("\n", fewer)
                : ""));
    }

    private static bool Regenerate => TextFileTests.Regenerate;

    [Theory]
    [InlineData("""<Setter Property="Content" Value="Guardar"/>""", 1)]
    [InlineData("""<Setter Property="ToolTip.Tip" Value="Sacar la letra"/>""", 1)]
    [InlineData("""<Setter Property="Content" Value="▶"/>""", 0)]
    [InlineData("""<Setter Property="Classes" Value="sign"/>""", 0)]
    public void The_counter_of_screens_counts_the_texts_of_styles(string setter, int expected)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, $"<Style>{setter}</Style>");
            Assert.Equal(expected, CountAxaml(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>The counter sees what it has to see, and not what it must not.</summary>
    [Theory]
    [InlineData("""    StatusText = "Se guardó la canción.";""", 1)]
    [InlineData("""    var title = $"Página {n} de {total}";""", 1)]
    [InlineData("""    Log.Information("Se abrió el programa en {Folder}", folder);""", 0)]
    [InlineData("""    throw new InvalidOperationException("No hay ventana principal");""", 0)]
    [InlineData("""    // Se dice «español», nunca «castellano».""", 0)]
    [InlineData("""    public const string SettingKey = "ui.language";""", 0)]
    [InlineData("""    new("pt-BR", "Português (Brasil)"), // no se traduce""", 0)]
    [InlineData("""    var url = "https://ecclesiacast.org/novedades y más";""", 0)]
    public void The_counter_of_code_counts_texts_for_people(string line, int expected)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, line);
            Assert.Equal(expected, CountCode(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
