using EcclesiaCast.Core.Remote;

namespace EcclesiaCast.Core.Tests.Remote;

public class StreamAddressTests
{
    [Theory]
    [InlineData(StreamHost.ThisPc, "http://localhost:8080/salida?pin=1234")]
    [InlineData(StreamHost.ByName, "http://IGLESIA-PC:8080/salida?pin=1234")]
    [InlineData(StreamHost.ByIp, "http://192.168.1.40:8080/salida?pin=1234")]
    public void Each_place_where_obs_runs_has_its_host(StreamHost where, string expected) =>
        Assert.Equal(expected, StreamAddress.Build(where, "IGLESIA-PC", "192.168.1.40", 8080, "/salida", "1234"));

    [Fact]
    public void The_full_screen_is_not_one_of_the_layers_of_words() =>
        Assert.Null(OutputChannels.FromPath(StreamAddress.ScreenPath));
}

public class ScreenPacingTests
{
    private static readonly TimeSpan Now = TimeSpan.Zero;

    [Theory]
    [InlineData(5, 125)]
    [InlineData(40, 200)]
    [InlineData(900, 1000)]
    public void The_pace_follows_what_taking_the_picture_costs(int costMs, int expectedMs) =>
        Assert.Equal(expectedMs, ScreenPacing.Interval(TimeSpan.FromMilliseconds(costMs), Now, lowPerformance: false).TotalMilliseconds);

    [Fact]
    public void A_screen_that_does_not_change_is_looked_at_less_often() =>
        Assert.Equal(300, ScreenPacing.Interval(TimeSpan.Zero, ScreenPacing.IdleAfter, lowPerformance: false).TotalMilliseconds);

    [Fact]
    public void Low_performance_sends_fewer_and_smaller_pictures()
    {
        Assert.Equal(500, ScreenPacing.Interval(TimeSpan.Zero, Now, lowPerformance: true).TotalMilliseconds);
        Assert.True(ScreenPacing.LongSide(true) < ScreenPacing.LongSide(false));
    }

    [Theory]
    [InlineData("IGLESIA-PC", false, "IGLESIA-PC")]
    [InlineData("Mac-de-la-iglesia", true, "Mac-de-la-iglesia.local")]
    [InlineData("Mac-de-la-iglesia.local", true, "Mac-de-la-iglesia.local")]
    public void A_Mac_is_found_by_its_name_with_local_behind(string machine, bool mac, string expected) =>
        Assert.Equal(expected, StreamAddress.NetworkName(machine, mac));
}
