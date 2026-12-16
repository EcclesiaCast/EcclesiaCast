namespace EcclesiaCast.Core.Remote;

/// <summary>
/// Slows down anyone trying PIN after PIN against the phone remote.
///
/// The remote is protected by four digits: a script on the church wifi walks
/// through them in seconds if nothing stands in the way. Locking the offender
/// out for a few minutes after a handful of misses turns those seconds into
/// days without ever getting in the way of a volunteer who fat-fingered the
/// PIN twice.
///
/// What counts is the number of <em>different</em> wrong PINs, however fast they
/// arrive. Not everything that asks is a person typing: the streaming page polls
/// several times a second, and a stale address in OBS repeats the same wrong PIN
/// over and over, which is one mistake and not a new guess.
///
/// Misses are counted per client address, so one phone locking itself out never
/// locks out the rest of the team. Because whoever changes address would get a
/// fresh allowance each time, there is also a ceiling across all of them: past
/// it, only the devices that already got in with the PIN they are sending are
/// listened to.
/// </summary>
public sealed class PinAttemptLimiter
{
    private readonly Dictionary<string, Attempts> _byClient = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<(string Client, string Pin)> _known = [];
    private readonly Queue<DateTimeOffset> _recent = new();
    private readonly int _maxAttempts;
    private readonly int _maxAcrossClients;
    private readonly TimeSpan _lockout;
    private readonly TimeSpan _window;
    private DateTimeOffset _closedUntil;

    /// <param name="maxAttempts">Different wrong PINs a client may send before the lockout starts.</param>
    /// <param name="lockout">How long a locked-out client has to wait.</param>
    /// <param name="window">
    /// Misses further apart than this are treated as unrelated, so a wrong PIN
    /// on three different Sundays never adds up to a lockout.
    /// </param>
    /// <param name="maxAcrossClients">Wrong PINs from everybody, within the window, before strangers are turned away.</param>
    public PinAttemptLimiter(
        int maxAttempts = 5,
        TimeSpan? lockout = null,
        TimeSpan? window = null,
        int maxAcrossClients = 30)
    {
        _maxAttempts = Math.Max(1, maxAttempts);
        _lockout = lockout ?? TimeSpan.FromMinutes(5);
        _window = window ?? TimeSpan.FromMinutes(5);
        _maxAcrossClients = Math.Max(1, maxAcrossClients);
    }

    /// <summary>
    /// How long <paramref name="client"/> still has to wait before
    /// <paramref name="candidate"/> is even looked at, or null when it may try.
    /// </summary>
    public TimeSpan? RetryAfter(string client, DateTimeOffset now, string? candidate = null)
    {
        if (_byClient.TryGetValue(client, out var attempts) && attempts.LockedUntil is { } until)
        {
            if (until > now)
                return until - now;

            // The wait is over: the client starts again from zero rather than one
            // miss away from another lockout.
            _byClient.Remove(client);
        }

        if (_closedUntil > now && !_known.Contains((client, Normalize(candidate))))
            return _closedUntil - now;

        return null;
    }

    /// <summary>Records a wrong PIN, which may start the lockout.</summary>
    public void RecordFailure(string client, string? candidate, DateTimeOffset now)
    {
        Forget(now);

        if (!_byClient.TryGetValue(client, out var attempts) || now - attempts.LastFailure > _window)
            attempts = new Attempts();

        // The same wrong PIN again is not a new guess.
        if (!attempts.Tried.Add(Normalize(candidate)))
            return;

        attempts.LastFailure = now;
        if (attempts.Tried.Count >= _maxAttempts)
            attempts.LockedUntil = now + _lockout;
        _byClient[client] = attempts;

        _recent.Enqueue(now);
        while (now - _recent.Peek() > _window)
            _recent.Dequeue();

        if (_recent.Count >= _maxAcrossClients)
        {
            _closedUntil = now + _lockout;
            _recent.Clear();
        }
    }

    /// <summary>
    /// Records a correct PIN. <paramref name="forgetFailures"/> is false for a
    /// PIN that opens less than the whole remote: knowing that one must not buy
    /// more guesses at the other.
    /// </summary>
    public void RecordSuccess(string client, string pin, bool forgetFailures = true)
    {
        _known.Add((client, Normalize(pin)));
        if (forgetFailures)
            _byClient.Remove(client);
    }

    /// <summary>
    /// Forgets every client. Whoever can reach the computer to restart the
    /// remote is already standing at it, so a volunteer who locked their own
    /// phone out has a way back in that does not involve waiting.
    /// </summary>
    public void Clear()
    {
        _byClient.Clear();
        _known.Clear();
        _recent.Clear();
        _closedUntil = default;
    }

    /// <summary>Clients currently being tracked. Exists for the tests.</summary>
    public int TrackedClients => _byClient.Count;

    /// <summary>Anything that is not four digits cannot be right: all of it counts as one guess.</summary>
    private static string Normalize(string? candidate) => RemotePin.IsValid(candidate) ? candidate : "?";

    /// <summary>
    /// Drops clients that are neither locked out nor within the window, so a
    /// flood of forged addresses cannot grow the table without bound.
    /// </summary>
    private void Forget(DateTimeOffset now)
    {
        if (_byClient.Count < 256)
            return;

        foreach (var (client, attempts) in _byClient.ToList())
        {
            var alive = attempts.LockedUntil is { } until ? until > now : now - attempts.LastFailure <= _window;
            if (!alive)
                _byClient.Remove(client);
        }
    }

    private sealed class Attempts
    {
        public HashSet<string> Tried { get; } = [];
        public DateTimeOffset LastFailure { get; set; }
        public DateTimeOffset? LockedUntil { get; set; }
    }
}
