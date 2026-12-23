using EcclesiaCast.Core.Spelling;

namespace EcclesiaCast.Presentation.Platform;

/// <summary>
/// The Spanish spelling checker of the text boxes (Avalonia; WPF uses the one
/// of Windows). Everything may take a moment, the first call above all, which
/// opens the dictionary: it is called outside the screen's thread, from any.
/// </summary>
public interface ISpellChecker
{
    /// <summary>The wrong words in the lines <paramref name="range"/> touches.</summary>
    IReadOnlyList<TextRange> Check(string text, TextRange range);

    /// <summary>What the word may have wanted to be, the likeliest first.</summary>
    IReadOnlyList<string> Suggest(string word);

    /// <summary>Adds a word to the church's own dictionary, for good.</summary>
    void Add(string word);

    /// <summary>A word was added: the open boxes look at their text again. On the thread of whoever added it.</summary>
    event EventHandler? WordsChanged;
}

/// <summary>The dictionary itself, already open (Hunspell). Used by one thread at a time.</summary>
public interface ISpellingWords
{
    bool Knows(string word);

    IEnumerable<string> Suggest(string word);

    /// <summary>Knows this word too from now on, until the program closes.</summary>
    void Learn(string word);
}
