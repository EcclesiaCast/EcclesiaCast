namespace EcclesiaCast.Desktop.Windows.Tests;

/// <summary>A window's pictures after the video card is reset, with pretend pictures and no wait.</summary>
public sealed class SteadyPicturesTests
{
    private readonly List<Pictures> _taken = [];
    private readonly Queue<TaskCompletionSource> _pauses = new();
    private int _failures;

    [Fact]
    public void Lost_pictures_are_taken_again_as_soon_as_the_card_is_back()
    {
        using var steady = Started();
        _failures = 2;

        _taken[0].Lost();
        Assert.True(_taken[0].Disposed);
        Assert.Null(steady.Current);
        EndPause();
        EndPause();
        Assert.Null(steady.Current);
        EndPause();

        Assert.Same(_taken[1], steady.Current);
        Assert.False(_taken[1].Disposed);
        // And it holds for the next time too.
        _taken[1].Lost();
        EndPause();
        Assert.Same(_taken[2], steady.Current);
    }

    [Fact]
    public void A_late_notice_of_the_old_ones_does_not_touch_the_new()
    {
        using var steady = Started();
        _taken[0].Lost();
        EndPause();

        _taken[0].Lost();

        Assert.Same(_taken[1], steady.Current);
        Assert.Empty(_pauses);
    }

    [Fact]
    public void Stopped_while_the_card_is_away_nothing_is_taken_again()
    {
        var steady = Started();
        _taken[0].Lost();

        steady.Dispose();
        EndPause();

        Assert.Single(_taken);
        Assert.Null(steady.Current);
    }

    [Fact]
    public void What_fails_the_first_time_is_told()
    {
        _failures = 1;

        Assert.Throws<InvalidOperationException>(() => Started());
    }

    private SteadyPictures<Pictures> Started()
    {
        var steady = new SteadyPictures<Pictures>(Take, work => _ = work(), Pause);
        steady.Start();
        return steady;
    }

    private Pictures Take(Action onLost)
    {
        if (_failures-- > 0)
            throw new InvalidOperationException("Sin placa de video");
        _taken.Add(new Pictures(onLost));
        return _taken[^1];
    }

    private Task Pause()
    {
        // Without RunContinuationsAsynchronously: what comes after runs inside EndPause.
        var pause = new TaskCompletionSource();
        _pauses.Enqueue(pause);
        return pause.Task;
    }

    private void EndPause() => _pauses.Dequeue().SetResult();

    private sealed class Pictures(Action onLost) : IDisposable
    {
        public Action Lost { get; } = onLost;

        public bool Disposed { get; private set; }

        public void Dispose() => Disposed = true;
    }
}
