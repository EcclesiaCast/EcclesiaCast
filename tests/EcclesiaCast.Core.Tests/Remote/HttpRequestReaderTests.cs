using System.Text;
using EcclesiaCast.Core.Remote;

namespace EcclesiaCast.Core.Tests.Remote;

public class HttpRequestReaderTests
{
    private static Task<HttpRequest?> Read(string text) =>
        HttpRequestReader.ReadAsync(new MemoryStream(Encoding.UTF8.GetBytes(text)), CancellationToken.None);

    [Fact]
    public async Task Reads_headers_and_a_body_counted_in_bytes()
    {
        const string body = """{"action":"año"}""";
        var request = await Read(
            "POST /api/cmd HTTP/1.1\r\nHost: localhost:8080\r\norigin: http://localhost:8080\r\n"
            + "Content-Type: application/json\r\nRange: bytes=0-\r\n"
            + $"Content-Length: {Encoding.UTF8.GetByteCount(body)}\r\n\r\n{body}");

        Assert.Equal(
            new HttpRequest("POST", "/api/cmd", "localhost:8080", "http://localhost:8080", "application/json", "bytes=0-", body),
            request);
    }

    [Fact]
    public async Task An_endless_line_is_dropped_without_reading_it_all()
    {
        var stream = new MemoryStream(new byte[10_000_000]);

        Assert.Null(await HttpRequestReader.ReadAsync(stream, CancellationToken.None));
        Assert.True(stream.Position < 2 * HttpRequestReader.MaxLineBytes);
    }

    [Theory]
    [InlineData(HttpRequestReader.MaxHeaders, true)]
    [InlineData(HttpRequestReader.MaxHeaders + 1, false)]
    public async Task Headers_have_a_ceiling(int count, bool accepted)
    {
        var headers = string.Concat(Enumerable.Range(0, count).Select(i => $"X-{i}: a\r\n"));

        Assert.Equal(accepted, await Read($"GET / HTTP/1.1\r\n{headers}\r\n") is not null);
    }

    [Theory]
    [InlineData("")]
    [InlineData("GET / HTTP/1.1\r\nHost: a\r\n")]
    [InlineData("GET / HTTP/1.1\r\nHost: a\r\nHost: b\r\n\r\n")]
    [InlineData("POST / HTTP/1.1\r\nContent-Length: 999999\r\n\r\n")]
    [InlineData("POST / HTTP/1.1\r\nContent-Length: 5\r\n\r\nab")]
    public async Task Cut_or_doubtful_requests_are_dropped(string text) =>
        Assert.Null(await Read(text));
}
