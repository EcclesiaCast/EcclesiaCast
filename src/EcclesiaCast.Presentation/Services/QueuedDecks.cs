using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// Decks are converted one at a time: PowerPoint runs only once, and two
/// conversions at once would open and quit it under each other. A conversion
/// waiting its turn can be cancelled before it starts, and the program
/// closing waits for the one in hand, so PowerPoint is not left running.
/// </summary>
public sealed class QueuedDecks(IDeckConverter inner) : IDeckConverter
{
    private readonly SemaphoreSlim _turn = new(1, 1);
    private readonly CancellationTokenSource _closing = new();

    public string? ToPdf(string deckPath, CancellationToken cancel = default) =>
        InTurn(token => inner.ToPdf(deckPath, token), cancel);

    public IReadOnlyList<string?>? ToPptx(IReadOnlyList<string> deckPaths, CancellationToken cancel = default) =>
        InTurn(token => inner.ToPptx(deckPaths, token), cancel);

    /// <summary>
    /// The program is closing: nothing else starts, and the conversion in hand
    /// is given <paramref name="patience"/> to end. False when it did not.
    /// </summary>
    public bool Close(TimeSpan patience)
    {
        _closing.Cancel();
        if (!_turn.Wait(patience))
            return false;

        _turn.Release();
        return true;
    }

    private T InTurn<T>(Func<CancellationToken, T> convert, CancellationToken cancel)
    {
        using var either = CancellationTokenSource.CreateLinkedTokenSource(cancel, _closing.Token);
        _turn.Wait(either.Token);
        try
        {
            either.Token.ThrowIfCancellationRequested();
            return convert(either.Token);
        }
        finally
        {
            _turn.Release();
        }
    }
}
