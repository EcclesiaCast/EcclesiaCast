using System.Reflection;
using WeCantSpell.Hunspell;

namespace EcclesiaCast.Desktop.Platform;

/// <summary>
/// The Spanish dictionary of LibreOffice (es_AR: it takes «tenés» and
/// «tienes»), read by Hunspell for .NET, which is all managed code: the same
/// on Windows and on a Mac, without internet. Both go inside the program
/// (Assets/Spelling), with the words that dictionary lacks and a church writes.
/// </summary>
public sealed class HunspellWords : ISpellingWords
{
    private readonly WordList _words;

    private HunspellWords(WordList words) => _words = words;

    /// <summary>Opens it: some tenths of a second, so never on the screen's thread.</summary>
    public static HunspellWords Open()
    {
        using var dictionary = Resource("es_AR.dic");
        using var affixes = Resource("es_AR.aff");
        var words = new HunspellWords(WordList.CreateFromStreams(dictionary, affixes));
        foreach (var word in ChurchWords())
            words.Learn(word);
        return words;
    }

    public bool Knows(string word) => _words.Check(word);

    public IEnumerable<string> Suggest(string word) => _words.Suggest(word);

    public void Learn(string word)
    {
        if (!_words.Check(word))
            _words.Add(word);
    }

    internal static IEnumerable<string> ChurchWords()
    {
        using var reader = new StreamReader(Resource("palabras-iglesia.txt"));
        while (reader.ReadLine() is { } line)
        {
            if (line.Length > 0 && line[0] != '#')
                yield return line;
        }
    }

    private static Stream Resource(string name) =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream("Spelling/" + name)
        ?? throw new InvalidOperationException($"The program has no {name}.");
}
