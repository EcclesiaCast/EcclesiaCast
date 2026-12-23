using System.Text;
using System.Text.RegularExpressions;
using EcclesiaCast.Core.Spelling;

namespace EcclesiaCast.Core.Tests.Spelling;

/// <summary>«diccionario.lex», shared with the WPF program.</summary>
public sealed class ChurchDictionaryTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ec-lex-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void It_is_made_as_WPF_makes_it()
    {
        var own = new ChurchDictionary(_folder);
        Assert.Equal(ChurchDictionary.SeedWords, own.Read());
        Assert.Equal(Path.Combine(_folder, "diccionario.lex"), own.Path);

        // The mark at the start: without it WPF may guess the accents wrong.
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, File.ReadAllBytes(own.Path)[..3]);
        Assert.Equal(
            Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(string.Concat(ChurchDictionary.SeedWords.Select(w => w + Environment.NewLine)))),
            File.ReadAllBytes(own.Path));
    }

    [Fact]
    public void Its_first_words_and_its_place_are_the_ones_of_WPF()
    {
        var wpf = File.ReadAllText(Path.Combine(Root(), "src", "EcclesiaCast.App", "Services", "SpellChecking.cs"));
        var list = wpf[wpf.IndexOf("SeedWords =", StringComparison.Ordinal)..];
        Assert.Equal(Regex.Matches(list, "\"([^\"]+)\"").Select(m => m.Groups[1].Value), ChurchDictionary.SeedWords);
        Assert.Contains($"\"EcclesiaCast\", \"{ChurchDictionary.FileName}\"", wpf);
    }

    [Fact]
    public void A_word_goes_at_the_end_once()
    {
        var own = new ChurchDictionary(_folder);
        own.Add("  Betsaida ");
        own.Add("Betsaida");
        Assert.Equal("Betsaida", own.Read()[^1]);
        Assert.Equal(ChurchDictionary.SeedWords.Count + 1, own.Read().Count);
    }

    [Fact]
    public void A_file_edited_by_hand_keeps_its_words()
    {
        Directory.CreateDirectory(_folder);
        var own = new ChurchDictionary(_folder);
        File.WriteAllText(own.Path, "#LID 11274\r\nZoé\r\n\r\nÑacurutú", new UTF8Encoding(true));
        own.Add("Tupãsy");
        Assert.Equal(["Zoé", "Ñacurutú", "Tupãsy"], own.Read());
    }

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "EcclesiaCast.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("No encontré la raíz del repositorio");
    }
}
