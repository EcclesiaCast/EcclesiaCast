using System.Net;
using EcclesiaCast.Core.Remote;

namespace EcclesiaCast.Core.Tests.Remote;

public class ConnectionLimiterTests
{
    private static readonly IPAddress Phone = IPAddress.Parse("192.168.1.2");
    private static readonly IPAddress Other = IPAddress.Parse("192.168.1.3");
    private static readonly IPAddress Third = IPAddress.Parse("192.168.1.4");

    [Fact]
    public void Each_device_has_its_ceiling_and_gets_room_back()
    {
        var limiter = new ConnectionLimiter(perDevice: 2, total: 10);

        Assert.True(limiter.TryEnter(Phone));
        Assert.True(limiter.TryEnter(Phone));
        Assert.False(limiter.TryEnter(Phone));
        Assert.True(limiter.TryEnter(Other));

        limiter.Leave(Phone);
        Assert.True(limiter.TryEnter(Phone));
    }

    [Fact]
    public void A_full_network_still_leaves_this_pc_in()
    {
        var limiter = new ConnectionLimiter(perDevice: 2, total: 2, local: 1);

        Assert.True(limiter.TryEnter(Phone));
        Assert.True(limiter.TryEnter(Other));
        Assert.False(limiter.TryEnter(Third));

        Assert.True(limiter.TryEnter(IPAddress.Loopback));
        Assert.False(limiter.TryEnter(IPAddress.Loopback));

        limiter.Leave(Phone);
        Assert.True(limiter.TryEnter(Third));
    }
}
