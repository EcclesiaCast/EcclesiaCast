using EcclesiaCast.Core.Spelling;
using Serilog;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The spelling checker: the words of a text (<see cref="SpellingText"/>)
/// against the Spanish dictionary and the church's own list. The dictionary is
/// opened the first time something is checked, not when the program starts.
/// </summary>
/// <param name="open">Opens the dictionary; it takes some tenths of a second.</param>
public sealed class SpellChecker(Func<ISpellingWords> open, ChurchDictionary own) : ISpellChecker
{
    /// <summary>As many as WPF's menu offers.</summary>
    public const int MostSuggestions = 6;

    private readonly Lock _lock = new();
    private ISpellingWords? _words;
    private bool _failed;
    private bool _ownPending;

    public event EventHandler? WordsChanged;

    public IReadOnlyList<TextRange> Check(string text, TextRange range)
    {
        var words = SpellingText.Words(text, range);
        if (words.Count == 0)
            return [];

        // The other boxes have those words marked.
        if (LearnOwnLate())
            WordsChanged?.Invoke(this, EventArgs.Empty);

        lock (_lock)
        {
            return Open() is { } known
                ? words.Where(w => !known.Knows(SpellingText.Plain(text.Substring(w.Start, w.Length)))).ToList()
                : [];
        }
    }

    public IReadOnlyList<string> Suggest(string word)
    {
        try
        {
            lock (_lock)
                return Open()?.Suggest(SpellingText.Plain(word)).Distinct().Take(MostSuggestions).ToList() ?? [];
        }
        catch (Exception ex)
        {
            // The menu waits for them: it opens all the same, to cut, copy and paste.
            Log.Warning(ex, "No se pudieron buscar sugerencias para una palabra");
            return [];
        }
    }

    public void Add(string word)
    {
        word = SpellingText.Plain(word.Trim());
        if (word.Length == 0)
            return;

        try
        {
            lock (_lock)
            {
                own.Add(word);
                Open()?.Learn(word);
            }
        }
        catch (Exception ex)
        {
            // The word stays marked: that it was not added is seen.
            Log.Warning(ex, "No se pudo agregar «{Word}» al diccionario", word);
            return;
        }

        WordsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Without a dictionary nothing is marked: writing never depends on it.</summary>
    private ISpellingWords? Open()
    {
        if (_words is not null || _failed)
            return _words;

        try
        {
            _words = open();
        }
        catch (Exception ex)
        {
            _failed = true;
            Log.Warning(ex, "No se pudo abrir el diccionario de español: no se marcan faltas");
            return null;
        }

        if (!LearnOwn())
            _ownPending = true;
        return _words;
    }

    /// <summary>
    /// The church's list, when it could not be read with the dictionary (a
    /// backup or an antivirus had it for a moment): tried again with each
    /// check, or its words would stay marked until the program is closed.
    /// </summary>
    private bool LearnOwnLate()
    {
        lock (_lock)
        {
            if (!_ownPending || !LearnOwn())
                return false;
            _ownPending = false;
            return true;
        }
    }

    private bool LearnOwn()
    {
        try
        {
            foreach (var word in own.Read())
                _words!.Learn(SpellingText.Plain(word));
            return true;
        }
        catch (Exception ex)
        {
            // Told once, not with every check.
            if (!_ownPending)
                Log.Warning(ex, "No se pudo cargar el diccionario propio");
            return false;
        }
    }
}
