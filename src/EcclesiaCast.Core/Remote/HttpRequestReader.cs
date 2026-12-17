using System.Text;

namespace EcclesiaCast.Core.Remote;

/// <summary>What the server needs to know of a request.</summary>
public sealed record HttpRequest(
    string Method, string Target, string? Host, string? Origin, string? ContentType, string? Range, string Body);

/// <summary>
/// Reads one request with a ceiling on everything: whoever sends an endless line
/// or endless headers is dropped instead of filling the memory.
/// </summary>
public static class HttpRequestReader
{
    public const int MaxLineBytes = 8 * 1024;
    public const int MaxHeaders = 50;
    public const int MaxBodyBytes = 64 * 1024;

    /// <summary>Null when the request is cut short, malformed or over a ceiling.</summary>
    public static async Task<HttpRequest?> ReadAsync(Stream stream, CancellationToken cancellation)
    {
        var source = new Source(stream);

        var requestLine = await source.ReadLineAsync(cancellation);
        if (string.IsNullOrWhiteSpace(requestLine))
            return null;

        var parts = requestLine.Split(' ');
        if (parts.Length < 2)
            return null;

        string? host = null, origin = null, contentType = null, range = null;
        var contentLength = 0;
        for (var count = 0; ; count++)
        {
            var header = await source.ReadLineAsync(cancellation);
            if (header is null)
                return null;
            if (header.Length == 0)
                break;
            if (count == MaxHeaders)
                return null;

            var colon = header.IndexOf(':');
            if (colon <= 0)
                continue;

            var name = header[..colon];
            var value = header[(colon + 1)..].Trim();

            // A second «Host» or «Origin» would leave in doubt which one was checked.
            if (name.Equals("Host", StringComparison.OrdinalIgnoreCase))
            {
                if (host is not null)
                    return null;
                host = value;
            }
            else if (name.Equals("Origin", StringComparison.OrdinalIgnoreCase))
            {
                if (origin is not null)
                    return null;
                origin = value;
            }
            else if (name.Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
                contentType = value;
            else if (name.Equals("Range", StringComparison.OrdinalIgnoreCase))
                range = value;
            else if (name.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
            {
                if (!int.TryParse(value, out contentLength) || contentLength is < 0 or > MaxBodyBytes)
                    return null;
            }
        }

        var body = await source.ReadBytesAsync(contentLength, cancellation);
        return body is null
            ? null
            : new HttpRequest(parts[0], parts[1], host, origin, contentType, range, Encoding.UTF8.GetString(body));
    }

    private sealed class Source(Stream stream)
    {
        private readonly byte[] _buffer = new byte[4096];
        private int _start;
        private int _end;

        private async Task<bool> FillAsync(CancellationToken cancellation)
        {
            _start = 0;
            _end = await stream.ReadAsync(_buffer, cancellation);
            return _end > 0;
        }

        public async Task<string?> ReadLineAsync(CancellationToken cancellation)
        {
            var line = new MemoryStream();
            while (true)
            {
                if (_start == _end && !await FillAsync(cancellation))
                    return null;

                var next = _buffer[_start++];
                if (next == '\n')
                    break;
                if (line.Length == MaxLineBytes)
                    return null;
                line.WriteByte(next);
            }

            return Encoding.UTF8.GetString(line.GetBuffer(), 0, (int)line.Length).TrimEnd('\r');
        }

        public async Task<byte[]?> ReadBytesAsync(int count, CancellationToken cancellation)
        {
            var result = new byte[count];
            var done = 0;
            while (done < count)
            {
                if (_start == _end && !await FillAsync(cancellation))
                    return null;

                var take = Math.Min(count - done, _end - _start);
                Array.Copy(_buffer, _start, result, done, take);
                _start += take;
                done += take;
            }

            return result;
        }
    }
}
