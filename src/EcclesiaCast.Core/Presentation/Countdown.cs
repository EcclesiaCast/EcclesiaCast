namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// The "we start in 5:00" screen that runs before a service.
///
/// It is pinned to a moment in time rather than to a number of seconds left,
/// so it stays honest: the projector can drop a few frames, the operator can
/// black the screen and bring it back, the stage display can start counting
/// halfway through, and every one of them still agrees on the clock.
/// </summary>
public sealed record Countdown(DateTimeOffset EndsAt, string Heading, string FinishedMessage)
{
    /// <summary>How it looks: typefaces, colours, glow.</summary>
    public CountdownStyle Style { get; init; } = CountdownStyle.Classic;

    /// <summary>
    /// False when it goes only to the stream («Sólo OBS»): the projector and
    /// the stage mirror of the projector leave it out.
    /// </summary>
    public bool OnScreen { get; init; } = true;

    /// <summary>
    /// What was left when the operator paused it; null while it runs. A paused
    /// countdown stops being pinned to a moment and holds this number until it
    /// is resumed.
    /// </summary>
    public TimeSpan? PausedLeft { get; init; }

    public bool IsPaused => PausedLeft is not null;

    /// <summary>Freezes it at what is left now. Pausing a paused one, or one that ended, changes nothing.</summary>
    public Countdown Pause(DateTimeOffset now) =>
        IsPaused || HasFinished(now) ? this : this with { PausedLeft = Remaining(now) };

    /// <summary>Starts it again from where it was frozen.</summary>
    public Countdown Resume(DateTimeOffset now) =>
        PausedLeft is { } left ? this with { EndsAt = now + left, PausedLeft = null } : this;

    /// <summary>
    /// Gives it more time (or takes some away with a negative amount). One
    /// that had already reached zero starts again from now; it never goes
    /// below zero.
    /// </summary>
    public Countdown AddTime(TimeSpan amount, DateTimeOffset now)
    {
        if (PausedLeft is { } left)
        {
            var paused = left + amount;
            return this with { PausedLeft = paused > TimeSpan.Zero ? paused : TimeSpan.Zero };
        }

        var from = HasFinished(now) ? now : EndsAt;
        var ends = from + amount;
        return this with { EndsAt = ends > now ? ends : now };
    }
    /// <summary>Starts a countdown that lasts <paramref name="minutes"/> from now.</summary>
    public static Countdown ForMinutes(double minutes, DateTimeOffset now, string heading, string finished) =>
        new(now.AddMinutes(minutes), heading, finished);

    /// <summary>
    /// Counts down to a time on the clock — "we start at 10:30". A time that
    /// already went by today is taken as tomorrow's, so setting up at 23:50
    /// for a 00:15 start does the obvious thing.
    /// </summary>
    public static Countdown UntilClock(TimeOnly clock, DateTimeOffset now, string heading, string finished)
    {
        var today = new DateTimeOffset(now.Year, now.Month, now.Day, clock.Hour, clock.Minute, 0, now.Offset);
        return new Countdown(today > now ? today : today.AddDays(1), heading, finished);
    }

    public TimeSpan Remaining(DateTimeOffset now)
    {
        var left = PausedLeft ?? EndsAt - now;
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    public bool HasFinished(DateTimeOffset now) =>
        PausedLeft is { } left ? left <= TimeSpan.Zero : now >= EndsAt;

    /// <summary>
    /// What the congregation reads. Seconds are rounded up, so a countdown of
    /// five minutes reads 5:00 the moment it starts instead of flashing 4:59.
    /// </summary>
    public string Format(DateTimeOffset now)
    {
        if (HasFinished(now))
            return string.IsNullOrWhiteSpace(FinishedMessage) ? "0:00" : FinishedMessage;

        var left = TimeSpan.FromSeconds(Math.Ceiling(Remaining(now).TotalSeconds));

        return left.TotalHours >= 1
            ? $"{(int)left.TotalHours}:{left.Minutes:00}:{left.Seconds:00}"
            : $"{left.Minutes}:{left.Seconds:00}";
    }
}
