namespace EcclesiaCast.Core.Spelling;

/// <summary>
/// The marked words of a text box while it is being written in. A change moves
/// the marks after it and takes away the ones it touches, at once and without
/// checking anything; what changed is kept in <see cref="Pending"/> until the
/// checker, on another thread, looks at it (<see cref="Take"/>, <see cref="Put"/>).
/// </summary>
public sealed class SpellingMarks
{
    private readonly List<TextRange> _marks = [];
    private TextRange? _pending;
    private TextRange? _taken;

    public string Text { get; private set; } = string.Empty;

    /// <summary>The marked words, in the order of the text.</summary>
    public IReadOnlyList<TextRange> Marks => _marks;

    /// <summary>What has to be checked again; null when nothing does.</summary>
    public TextRange? Pending => _pending;

    /// <summary>The text is now <paramref name="text"/>: only where it differs is checked again.</summary>
    public void Change(string text)
    {
        var old = Text;
        if (ReferenceEquals(old, text) || old == text)
            return;

        var prefix = old.AsSpan().CommonPrefixLength(text);
        var most = Math.Min(old.Length, text.Length) - prefix;
        var suffix = 0;
        while (suffix < most && old[old.Length - 1 - suffix] == text[text.Length - 1 - suffix])
            suffix++;

        var oldEnd = old.Length - suffix;
        var moved = text.Length - old.Length;
        Text = text;

        // A word the change touches, even at its edge, may be another word now.
        _marks.RemoveAll(m => m.End >= prefix && m.Start <= oldEnd);
        for (var i = 0; i < _marks.Count; i++)
        {
            if (_marks[i].Start > oldEnd)
                _marks[i] = _marks[i] with { Start = _marks[i].Start + moved };
        }

        var changed = new TextRange(prefix, text.Length - suffix - prefix);
        _pending = Join(Moved(_pending), changed);
        // What was being checked no longer is of this text: again with the rest.
        if (_taken is not null)
            _pending = Join(Moved(_taken), _pending.Value);
        _taken = null;

        TextRange? Moved(TextRange? range)
        {
            if (range is not { } r)
                return null;
            var start = r.Start <= prefix ? r.Start : Math.Max(prefix, r.Start + moved);
            var end = r.End >= oldEnd ? r.End + moved : Math.Min(r.End, prefix);
            return new TextRange(start, Math.Max(0, end - start));
        }
    }

    /// <summary>Everything again: the dictionary has other words now.</summary>
    public void ChangeAll()
    {
        _taken = null;
        _pending = new TextRange(0, Text.Length);
    }

    /// <summary>
    /// The lines to check now, to give back to <see cref="Put"/>; null when
    /// there is nothing to check.
    /// </summary>
    public TextRange? Take()
    {
        if (_pending is not { } pending)
            return null;
        _pending = null;
        _taken = SpellingText.WholeLines(Text, pending);
        return _taken;
    }

    /// <summary>
    /// The wrong words found in what <see cref="Take"/> gave. False when the
    /// text changed meanwhile: they are of another text and are left out (it
    /// is pending again).
    /// </summary>
    public bool Put(TextRange range, IEnumerable<TextRange> wrong)
    {
        if (_taken != range)
            return false;

        _taken = null;
        _marks.RemoveAll(m => m.Start >= range.Start && m.End <= range.End);
        var at = _marks.FindIndex(m => m.Start >= range.End);
        _marks.InsertRange(at < 0 ? _marks.Count : at, wrong);
        return true;
    }

    /// <summary>The marked word at a place of the text (inside it or at its edge).</summary>
    public TextRange? At(int index)
    {
        foreach (var mark in _marks)
        {
            if (mark.Touches(index))
                return mark;
        }

        return null;
    }

    /// <summary>Takes the marks of a word away («Ignorar en este texto»).</summary>
    public void Remove(Func<string, bool> word) =>
        _marks.RemoveAll(m => word(Text.Substring(m.Start, m.Length)));

    private static TextRange Join(TextRange? one, TextRange other)
    {
        if (one is not { } first)
            return other;
        var start = Math.Min(first.Start, other.Start);
        return new TextRange(start, Math.Max(first.End, other.End) - start);
    }
}
