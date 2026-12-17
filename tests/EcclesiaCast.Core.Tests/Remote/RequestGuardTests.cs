using EcclesiaCast.Core.Remote;

namespace EcclesiaCast.Core.Tests.Remote;

public class RequestGuardTests
{
    private static readonly string[] Names = ["SALA-PC", "compu-de-niñez"];

    [Theory]
    [InlineData("192.168.1.40:8080")]
    [InlineData("127.0.0.1")]
    [InlineData("[::1]:8080")]
    [InlineData("localhost:8080")]
    [InlineData("SALA-PC:8080")]
    [InlineData("sala-pc.local:8080")]
    [InlineData("xn--compu-de-niez-skb:8080")]
    public void Addresses_of_this_pc_are_allowed(string host) =>
        Assert.True(RequestGuard.IsAllowedHost(host, Names));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ajeno.example:8080")]
    [InlineData("localhost.ajeno.example")]
    [InlineData("sala-pc.ajeno.example")]
    [InlineData("192.168.1.40.ajeno.example")]
    [InlineData("1234:8080")]
    [InlineData("localhost:8080@ajeno.example")]
    [InlineData("[ajeno]:8080")]
    public void Other_names_are_refused(string? host) =>
        Assert.False(RequestGuard.IsAllowedHost(host, Names));

    [Theory]
    [InlineData(null, "192.168.1.40:8080", true)]
    [InlineData("http://192.168.1.40:8080", "192.168.1.40:8080", true)]
    [InlineData("http://SALA-PC:8080", "sala-pc:8080", true)]
    [InlineData("http://ajeno.example", "192.168.1.40:8080", false)]
    [InlineData("http://192.168.1.40:9000", "192.168.1.40:8080", false)]
    [InlineData("https://192.168.1.40:8080", "192.168.1.40:8080", false)]
    [InlineData("null", "192.168.1.40:8080", false)]
    public void Origin_has_to_be_this_server(string? origin, string host, bool expected) =>
        Assert.Equal(expected, RequestGuard.IsSameOrigin(origin, host));

    [Theory]
    [InlineData("application/json", true)]
    [InlineData("Application/JSON; charset=utf-8", true)]
    [InlineData("text/plain", false)]
    [InlineData("application/x-www-form-urlencoded", false)]
    [InlineData(null, false)]
    public void Only_json_bodies_are_orders(string? contentType, bool expected) =>
        Assert.Equal(expected, RequestGuard.IsJson(contentType));
}
