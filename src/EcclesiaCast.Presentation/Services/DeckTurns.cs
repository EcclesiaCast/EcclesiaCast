using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.Services;

/// <summary>A presentation could not be brought in; the message is for the operator.</summary>
public sealed class DeckException(string message) : Exception(message);

/// <summary>
/// The queue for PowerPoint: one conversion at a time. A conversion cannot be
/// cut short, and PowerPoint may stop at a question of its own (a password)
/// that nobody sees: whoever waits behind one that does not end is told so
/// instead of waiting for ever.
/// </summary>
/// <param name="perDeck">How long one presentation may take before those behind it give up.</param>
public sealed class DeckTurns(TimeSpan perDeck)
{
    /// <summary>Far more than a big presentation takes on a slow computer.</summary>
    public static readonly TimeSpan LongestDeck = TimeSpan.FromMinutes(5);

    private static readonly TimeSpan LookEvery = TimeSpan.FromMilliseconds(250);

    private readonly SemaphoreSlim _turn = new(1, 1);

    /// <summary>When the one in hand should have ended, in <see cref="Environment.TickCount64"/>.</summary>
    private long _overdueAt = long.MaxValue;

    /// <summary>Waits its turn and converts <paramref name="decks"/> presentations.</summary>
    /// <exception cref="DeckException">The one in front does not end.</exception>
    public T Run<T>(int decks, Func<T> convert, CancellationToken cancel)
    {
        while (!_turn.Wait(LookEvery, cancel))
        {
            if (Environment.TickCount64 > Volatile.Read(ref _overdueAt))
                throw new DeckException(Textos.Medios_PowerPoint_Ocupado);
        }

        try
        {
            Volatile.Write(ref _overdueAt,
                Environment.TickCount64 + (long)(perDeck.TotalMilliseconds * Math.Max(1, decks)));
            cancel.ThrowIfCancellationRequested();
            return convert();
        }
        finally
        {
            Volatile.Write(ref _overdueAt, long.MaxValue);
            _turn.Release();
        }
    }

    /// <summary>Waits for the one in hand. False when it did not end in time.</summary>
    public bool WaitIdle(TimeSpan patience)
    {
        if (!_turn.Wait(patience))
            return false;

        _turn.Release();
        return true;
    }
}
