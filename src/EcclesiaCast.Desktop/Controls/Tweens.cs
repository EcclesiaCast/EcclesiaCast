using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// Movements drawn frame by frame from a clock of this program (batch 28j):
/// the entrance and exit of the words and the steps of a carrusel. Each
/// frame the screen draws, every running movement is told how far along it
/// is (0 to 1) and puts its layers there (the numbers are in
/// <c>EcclesiaCast.Presentation.Rendering.TransitionSteps</c>).
///
/// Avalonia's own animations (<see cref="Fades"/>) read a clock nobody else
/// can turn, so a test of one has to wait for the real time to pass and
/// fails when the computer is busy. These read <see cref="Now"/>: a test
/// puts a clock of its own there and calls <see cref="Step"/> to draw the
/// start, the middle and the end of a movement without waiting at all.
/// </summary>
internal static class Tweens
{
    private static readonly Stopwatch Watch = Stopwatch.StartNew();

    private static readonly List<Tween> Running = [];

    /// <summary>The time the movements read: the real one, or a test's.</summary>
    internal static Func<TimeSpan> Now { get; set; } = RealNow;

    internal static TimeSpan RealNow() => Watch.Elapsed;

    /// <summary>How many movements are under way.</summary>
    internal static int Count => Running.Count;

    /// <summary>
    /// Starts moving something over <paramref name="length"/>: <paramref name="apply"/>
    /// is called at once with 0 and then on every frame <paramref name="owner"/>'s
    /// window draws, ending with exactly 1; then <paramref name="done"/>. With no
    /// time, or nothing on screen to draw it, it goes straight to the end.
    /// </summary>
    public static Tween Run(Visual owner, TimeSpan length, Action<double> apply, Action? done = null,
        int framesPerSecond = 0)
    {
        var tween = new Tween(owner, Now(), length, apply, done, framesPerSecond);
        if (length <= TimeSpan.Zero || TopLevel.GetTopLevel(owner) is null)
        {
            tween.Finish();
            return tween;
        }

        Running.Add(tween);
        tween.WatchOwner();
        apply(0);
        tween.AskForFrame();
        return tween;
    }

    /// <summary>Puts every running movement where the clock says it is.</summary>
    internal static void Step()
    {
        foreach (var tween in Running.ToArray())
            tween.Advance();
    }

    internal static void Forget(Tween tween) => Running.Remove(tween);
}

/// <summary>One movement under way (see <see cref="Tweens"/>).</summary>
internal sealed class Tween
{
    private readonly Visual _owner;
    private readonly TimeSpan _start;
    private readonly TimeSpan _length;
    private readonly Action<double> _apply;
    private readonly Action? _done;
    private readonly TimeSpan _frame;
    private TimeSpan _lastDrawn;
    private bool _frameAsked;

    internal Tween(Visual owner, TimeSpan start, TimeSpan length, Action<double> apply, Action? done, int framesPerSecond)
    {
        _owner = owner;
        _start = start;
        _lastDrawn = start;
        _length = length;
        _apply = apply;
        _done = done;
        _frame = framesPerSecond > 0 ? TimeSpan.FromSeconds(1.0 / framesPerSecond) : TimeSpan.Zero;
    }

    /// <summary>False once it got to the end or was stopped.</summary>
    public bool IsRunning { get; private set; } = true;

    /// <summary>Stops it where it is: the end is never drawn and <c>done</c> is not called.</summary>
    public void Stop()
    {
        IsRunning = false;
        _stopped = true;
        _owner.DetachedFromVisualTree -= OnOwnerDetached;
        Tweens.Forget(this);
    }

    /// <summary>True once someone stopped it: a pending end is not drawn.</summary>
    private bool _stopped;

    internal void WatchOwner() => _owner.DetachedFromVisualTree += OnOwnerDetached;

    /// <summary>
    /// Its window closed (or it left the screen) with a frame still asked
    /// for: that frame never comes, and the movement would stay in the list
    /// for good, holding the window and its copies (review of 28j). It ends
    /// where it was going, but only once Avalonia has finished taking the
    /// window apart: the end may take a layer off (the copy of the words),
    /// and doing that in the middle of it breaks Avalonia (an index out of
    /// range in OnDetachedFromVisualTree, seen in batch 28j).
    /// </summary>
    private void OnOwnerDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (!IsRunning)
            return;

        IsRunning = false;
        _owner.DetachedFromVisualTree -= OnOwnerDetached;
        Tweens.Forget(this);
        Dispatcher.UIThread.Post(() =>
        {
            if (!_stopped)
                End();
        });
    }

    internal void Advance()
    {
        if (!IsRunning)
            return;

        var now = Tweens.Now();
        var t = _length <= TimeSpan.Zero ? 1 : Math.Clamp((now - _start) / _length, 0, 1);
        if (t >= 1)
        {
            Finish();
            return;
        }

        // A movement drawn at fewer frames a second skips the ones in between.
        if (now - _lastDrawn >= _frame)
        {
            _lastDrawn = now;
            _apply(t);
        }

        AskForFrame();
    }

    internal void Finish()
    {
        IsRunning = false;
        _owner.DetachedFromVisualTree -= OnOwnerDetached;
        Tweens.Forget(this);
        End();
    }

    private void End()
    {
        _apply(1);
        _done?.Invoke();
    }

    internal void AskForFrame()
    {
        if (_frameAsked || !IsRunning)
            return;

        // The window went away: the movement ends where it was going.
        if (TopLevel.GetTopLevel(_owner) is not { } top)
        {
            Finish();
            return;
        }

        _frameAsked = true;
        top.RequestAnimationFrame(_ =>
        {
            _frameAsked = false;
            Advance();
        });
    }
}
