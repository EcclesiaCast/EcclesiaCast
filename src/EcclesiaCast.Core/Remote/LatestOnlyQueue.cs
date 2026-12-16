namespace EcclesiaCast.Core.Remote;

/// <summary>
/// Runs one piece of work at a time, and of those a same caller left waiting
/// only the newest: the others are answered without doing anything. It is what
/// keeps searches from piling up on the UI thread.
/// </summary>
public sealed class LatestOnlyQueue
{
    private readonly SemaphoreSlim _turn = new(1, 1);
    private readonly Dictionary<string, long> _latest = [];
    private long _ticket;

    /// <summary><c>Ran</c> is false when a newer request of the same caller replaced this one.</summary>
    public async Task<(bool Ran, T? Result)> RunAsync<T>(
        string caller, Func<Task<T>> work, CancellationToken cancellation = default)
    {
        long mine;
        lock (_latest)
            _latest[caller] = mine = ++_ticket;

        await _turn.WaitAsync(cancellation);
        try
        {
            lock (_latest)
            {
                if (_latest[caller] != mine)
                    return (false, default);
            }

            return (true, await work());
        }
        finally
        {
            _turn.Release();
        }
    }
}
