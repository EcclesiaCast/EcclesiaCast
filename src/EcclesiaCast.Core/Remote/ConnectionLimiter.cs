using System.Net;

namespace EcclesiaCast.Core.Remote;

/// <summary>
/// How many connections may be open at once, per computer and among all of
/// them. This PC (OBS, vMix, the app's own views) has its own allowance and does
/// not count against the total, so the network cannot leave the stream out.
/// Safe to call from several threads.
/// </summary>
public sealed class ConnectionLimiter(int perDevice = 32, int total = 128, int local = 64)
{
    private readonly Dictionary<IPAddress, int> _open = [];
    private readonly object _lock = new();
    private int _remote;

    /// <summary>False when there is no room; otherwise call <see cref="Leave"/> when done.</summary>
    public bool TryEnter(IPAddress address)
    {
        var isLocal = IPAddress.IsLoopback(address);
        lock (_lock)
        {
            var mine = _open.GetValueOrDefault(address);
            if (mine >= (isLocal ? local : perDevice) || (!isLocal && _remote >= total))
                return false;

            _open[address] = mine + 1;
            if (!isLocal)
                _remote++;
            return true;
        }
    }

    public void Leave(IPAddress address)
    {
        lock (_lock)
        {
            if (!_open.TryGetValue(address, out var mine))
                return;

            if (mine == 1)
                _open.Remove(address);
            else
                _open[address] = mine - 1;

            if (!IPAddress.IsLoopback(address))
                _remote--;
        }
    }
}
