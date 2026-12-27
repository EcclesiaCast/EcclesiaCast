using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The files of texts (Presentation/Strings/Textos*.resx, docs/plan-idiomas.md,
/// section 3): every key in every language, the pseudo-language made from the
/// Spanish texts, and every key the screens and the code ask for written in
/// Spanish. Run with ECCLESIACAST_REGENERAR_TEXTOS=1 to write the
/// pseudo-language again after adding or changing a Spanish text.
/// </summary>
public sealed partial class TextFileTests
{
    internal static string Root
    {
        get
        {
            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "EcclesiaCast.slnx")))
                folder = folder.Parent;
            return folder!.FullName;
        }
    }

    internal static bool Regenerate => Environment.GetEnvironmentVariable("ECCLESIACAST_REGENERAR_TEXTOS") == "1";

    private static string StringsFolder => Path.Combine(Root, "src", "EcclesiaCast.Presentation", "Strings");

    private static string FileOf(string? language) =>
        Path.Combine(StringsFolder, language is null ? "Textos.resx" : $"Textos.{language}.resx");

    /// <summary>The key and text of each entry of a .resx file, in the order written.</summary>
    internal static List<KeyValuePair<string, string>> Read(string path) =>
        XDocument.Load(path).Root!.Elements("data")
            .Select(d => KeyValuePair.Create(d.Attribute("name")!.Value, d.Element("value")?.Value ?? ""))
            .ToList();

    private static Dictionary<string, string> Spanish => Read(FileOf(null)).ToDictionary();

    [GeneratedRegex(@"\{[^{}]*\}")]
    private static partial Regex Placeholder();

    /// <summary>A date is written as each language does: «{0:d/M/yyyy}» in Spanish, «{0:d}» elsewhere.</summary>
    [GeneratedRegex(@":(d|g|d/M/yyyy|dd/MM/yyyy HH:mm)\}")]
    private static partial Regex DateShape();

    /// <summary>«{0:verse|verses}» only chooses a word for the number «{0}» already shows.</summary>
    private static string Places(string text) =>
        string.Join(" ", Placeholder().Matches(DateShape().Replace(text, "}")).Select(m => m.Value).Where(v => !v.Contains('|')).Order(StringComparer.Ordinal));

    [Fact]
    public void The_spanish_texts_have_no_repeated_or_empty_key()
    {
        var entries = Read(FileOf(null));
        Assert.NotEmpty(entries);
        Assert.Empty(entries.GroupBy(e => e.Key).Where(g => g.Count() > 1).Select(g => g.Key));
        Assert.Empty(entries.Where(e => string.IsNullOrWhiteSpace(e.Value)).Select(e => e.Key));
    }

    /// <summary>
    /// A translation has only keys that Spanish has, none empty, and the same
    /// places for numbers and names ({0}, {n}). A key not translated yet is
    /// only a warning: the program shows the Spanish text (I8 translates).
    /// </summary>
    [Theory]
    [InlineData("pt-BR")]
    [InlineData("en")]
    [InlineData("it")]
    public void Every_key_is_in_every_language(string language)
    {
        var spanish = Spanish;
        var translated = Read(FileOf(language)).ToDictionary();

        var errors = new List<string>();
        errors.AddRange(translated.Keys.Where(k => !spanish.ContainsKey(k)).Select(k => $"{k}: no está en español"));
        errors.AddRange(translated.Where(t => string.IsNullOrWhiteSpace(t.Value)).Select(t => $"{t.Key}: vacío"));
        errors.AddRange(translated
            .Where(t => spanish.TryGetValue(t.Key, out var es) && Places(es) != Places(t.Value))
            .Select(t => $"{t.Key}: los lugares {{…}} no coinciden con el español"));
        Assert.True(errors.Count == 0, $"Textos.{language}.resx:\n" + string.Join("\n", errors));

        var missing = spanish.Keys.Where(k => !translated.ContainsKey(k)).ToList();
        if (missing.Count > 0)
            TestContext.Current.AddWarning(
                $"Textos.{language}.resx no tiene {missing.Count} texto(s); se ve el español: {string.Join(", ", missing.Take(20))}");
    }

    [Fact]
    public void The_pseudo_language_is_made_from_the_spanish_texts()
    {
        var path = FileOf(UiLanguage.Pseudo);
        var expected = PseudoFile(Read(FileOf(null)));
        var written = File.Exists(path) ? File.ReadAllText(path) : "";
        if (Normal(written) == Normal(expected))
            return;

        if (Regenerate)
        {
            File.WriteAllText(path, expected, new UTF8Encoding(false));
            return;
        }

        Assert.Fail("Textos.qps-ploc.resx no está al día con Textos.resx: correr las pruebas con "
                    + "ECCLESIACAST_REGENERAR_TEXTOS=1 lo escribe de nuevo.");
    }

    private static string Normal(string text) => text.Replace("\r\n", "\n").Trim();

    private static string PseudoFile(IEnumerable<KeyValuePair<string, string>> spanish)
    {
        var file = new StringBuilder();
        file.Append("""
            <?xml version="1.0" encoding="utf-8"?>
            <!-- The pseudo-language: made by TextFileTests from Textos.resx. Never edit it by hand. -->
            <root>
              <resheader name="resmimetype">
                <value>text/microsoft-resx</value>
              </resheader>
              <resheader name="version">
                <value>2.0</value>
              </resheader>
              <resheader name="reader">
                <value>System.Resources.ResXResourceReader, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value>
              </resheader>
              <resheader name="writer">
                <value>System.Resources.ResXResourceWriter, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value>
              </resheader>

            """);
        foreach (var (key, text) in spanish)
        {
            file.Append($"  <data name=\"{Escape(key)}\" xml:space=\"preserve\">\n");
            file.Append($"    <value>{Escape(PseudoLanguage.Of(text))}</value>\n");
            file.Append("  </data>\n");
        }
        file.Append("</root>\n");
        return file.ToString().Replace("\r\n", "\n");
    }

    private static string Escape(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    [GeneratedRegex(@"\{\w+:T\s+'?(?<key>[^'}\s]+)'?\s*\}")]
    private static partial Regex ScreenKey();

    [GeneratedRegex(@"TextLookup\.Get\(""(?<key>[^""]+)""\)")]
    private static partial Regex CodeKey();

    /// <summary>
    /// What {t:T …} and TextLookup.Get("…") ask for exists in Spanish: a
    /// mistyped key would show ⟦the key⟧ on the screen.
    /// </summary>
    [Fact]
    public void Every_key_asked_for_is_written_in_spanish()
    {
        var spanish = Spanish;
        var asked = new List<(string File, string Key)>();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(Root, "src", "EcclesiaCast.Desktop"), "*.axaml", SearchOption.AllDirectories))
            asked.AddRange(ScreenKey().Matches(File.ReadAllText(file)).Select(m => (file, m.Groups["key"].Value)));
        foreach (var project in new[] { "EcclesiaCast.Desktop", "EcclesiaCast.Presentation" })
        {
            foreach (var file in Directory.EnumerateFiles(Path.Combine(Root, "src", project), "*.cs", SearchOption.AllDirectories))
                asked.AddRange(CodeKey().Matches(File.ReadAllText(file)).Select(m => (file, m.Groups["key"].Value)));
        }

        Assert.NotEmpty(asked);
        var unknown = asked.Where(a => !spanish.ContainsKey(a.Key))
            .Select(a => $"{Path.GetFileName(a.File)}: {a.Key}").ToList();
        Assert.True(unknown.Count == 0, "Claves que no están en Textos.resx:\n" + string.Join("\n", unknown));
    }

    /// <summary>
    /// The languages are built into the program: a satellite per language,
    /// the pseudo-language included, and a key read in each one.
    /// </summary>
    [Theory]
    [InlineData("es", "General")]
    [InlineData("pt-BR", "Geral")]
    [InlineData("en", "General")]
    [InlineData("it", "Generale")]
    [InlineData("qps-ploc", "[Ĝëñëŕãľ ~~~]")]
    public void Each_language_reads_its_own_text(string language, string expected) =>
        Assert.Equal(expected, Textos.ResourceManager.GetString("Ajustes.General", CultureInfo.GetCultureInfo(language)));
}
