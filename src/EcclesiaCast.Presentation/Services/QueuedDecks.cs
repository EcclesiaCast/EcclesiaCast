using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// Decks are converted one at a time: PowerPoint runs only once, and two
/// conversions at once would open and quit it under each other. A conversion
/// waiting its turn can be cancelled before it starts, and the program
/// closing waits for the one in hand, so PowerPoint is not left running.
///
/// A deck that asks for a password never reaches PowerPoint, which would stop
/// at the question; and one PowerPoint could not open says so, instead of
/// passing for a computer without PowerPoint.
/// </summary>
public sealed class QueuedDecks(IDeckConverter inner, TimeSpan? longestDeck = null) : IDeckConverter
{
    private readonly DeckTurns _turns = new(longestDeck ?? DeckTurns.LongestDeck);
    private readonly CancellationTokenSource _closing = new();

    public bool IsInstalled => inner.IsInstalled;

    public string? ToPdf(string deckPath, CancellationToken cancel = default)
    {
        if (!inner.IsInstalled)
            return null;
        if (DeckPassword.IsAsked(deckPath))
            throw new DeckException(Textos.Medios_PowerPoint_ConClave);

        return InTurn(
            1,
            token =>
            {
                // What was made is given back even if it was cancelled: whoever asked deletes it.
                if (inner.ToPdf(deckPath, token) is { } made)
                    return made;
                token.ThrowIfCancellationRequested();
                throw new DeckException(Textos.Medios_PowerPoint_NoSePudo);
            },
            cancel);
    }

    public IReadOnlyList<string?>? ToPptx(IReadOnlyList<string> deckPaths, CancellationToken cancel = default)
    {
        if (!inner.IsInstalled)
            return null;

        // Those with a password are left without a copy, as any other PowerPoint could not open.
        var open = deckPaths.Where(p => !DeckPassword.IsAsked(p)).ToList();
        if (open.Count == 0)
            return new string?[deckPaths.Count];

        return InTurn(open.Count, token => inner.ToPptx(open, token), cancel) is { } made
            ? [.. deckPaths.Select(p => open.IndexOf(p) is >= 0 and var i ? made[i] : null)]
            : null;
    }

    /// <summary>
    /// The program is closing: nothing else starts, and the conversion in hand
    /// is given <paramref name="patience"/> to end. False when it did not.
    /// </summary>
    public bool Close(TimeSpan patience)
    {
        _closing.Cancel();
        return _turns.WaitIdle(patience);
    }

    private T InTurn<T>(int decks, Func<CancellationToken, T> convert, CancellationToken cancel)
    {
        using var either = CancellationTokenSource.CreateLinkedTokenSource(cancel, _closing.Token);
        return _turns.Run(decks, () => convert(either.Token), either.Token);
    }
}
