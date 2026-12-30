using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Threading;
using EcclesiaCast.Core.Remote;
using EcclesiaCast.Core.Songs;
using Serilog;

namespace EcclesiaCast.App.Remote;

/// <summary>
/// A tiny web server so the operator can drive the projection from a phone on
/// the church's own wifi — useful when whoever is preaching wants to move the
/// slides themselves.
///
/// It is written straight on a <see cref="TcpListener"/> rather than
/// HttpListener because the latter needs an administrator-registered URL
/// reservation for anything beyond localhost, which no church volunteer is
/// going to set up. Only a handful of fixed routes exist, every one of them
/// behind a PIN.
/// </summary>
public sealed class RemoteControlServer : IDisposable
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        // The style of a layer travels with its plate and position as words.
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly IRemoteHost _host;

    // Requests are served in parallel, so the limiter — which is plain
    // single-threaded logic — is only ever touched under this lock.
    private readonly PinAttemptLimiter _limiter = new();
    private readonly object _limiterLock = new();

    // Nothing here needs a PIN to open a connection, so everything a connection
    // can take — how many, how long, how much — has a ceiling.
    private static readonly TimeSpan RequestDeadline = TimeSpan.FromSeconds(10);

    // Per piece sent, not for the whole answer: a long video keeps downloading
    // as long as the player keeps taking it.
    private static readonly TimeSpan SendDeadline = TimeSpan.FromSeconds(60);
    private const int SendPiece = 81920;

    private readonly ConnectionLimiter _connections = new();
    private readonly LatestOnlyQueue _searches = new();
    private readonly string[] _machineNames = MachineNames();

    private TcpListener? _listener;
    private CancellationTokenSource? _cancellation;

    public RemoteControlServer(IRemoteHost host) => _host = host;

    public bool IsRunning => _listener is not null;

    public int Port { get; private set; }

    /// <summary>Four digits the phone has to send with every request.</summary>
    public string Pin { get; private set; } = string.Empty;

    /// <summary>Four digits used only by the private musician view.</summary>
    public string MusicianPin { get; private set; } = string.Empty;

    /// <summary>
    /// The PIN carried in the OBS / vMix addresses. It is not the phone's: it
    /// only opens the streaming pages, so whoever sets up OBS (or sees its
    /// address) cannot drive the projection from a phone.
    /// </summary>
    public string ObsPin { get; private set; } = string.Empty;

    /// <summary>The address to type into the phone, e.g. http://192.168.1.40:8080.</summary>
    public string Address => $"http://{LocalAddress()}:{Port}";

    /// <summary>
    /// The URL to paste into OBS or vMix: the projected words over
    /// transparency, with the PIN carried along because a browser source has
    /// no way to ask for one.
    /// </summary>
    public string BroadcastAddress => $"{BroadcastBase}/salida?pin={ObsPin}";

    /// <summary>The streaming page of one channel (everything, or only the Bible, the songs or the announcements), with the PIN.</summary>
    public string BroadcastAddressFor(OutputChannel channel) => $"{BroadcastBase}{OutputChannels.Path(channel)}?pin={ObsPin}";

    /// <summary>
    /// «localhost» for OBS or vMix on this same PC: unlike the network IP, which
    /// the router hands out again after a reboot, it never changes, so the
    /// address pasted into OBS keeps working.
    /// </summary>
    private string BroadcastBase => $"http://localhost:{Port}";

    /// <summary>The same stream page for OBS on another PC of the network, by this PC's name (the IP can change).</summary>
    public string NetworkBroadcastAddress => $"http://{Environment.MachineName}:{Port}/salida?pin={ObsPin}";

    /// <summary>The address by this PC's name, for when the network's IP changed since the QR was scanned.</summary>
    public string NameAddress => $"http://{Environment.MachineName}.local:{Port}";

    /// <summary>
    /// Hands out a new PIN. Every phone and every OBS address with the old one
    /// stops working (their next request is answered «pin»), and the wrong-PIN
    /// counters start over so nobody is left locked out by the old one.
    /// </summary>
    public string ChangePin()
    {
        lock (_limiterLock)
        {
            do { Pin = RemotePin.Generate(Pin); } while (Pin == ObsPin || Pin == MusicianPin);
            _limiter.Clear();
        }

        Log.Information("Control remoto: se cambió el PIN");
        return Pin;
    }

    /// <summary>A new PIN for the private musician view only.</summary>
    public string ChangeMusicianPin()
    {
        lock (_limiterLock)
        {
            do { MusicianPin = RemotePin.Generate(MusicianPin); } while (MusicianPin == Pin || MusicianPin == ObsPin);
            _limiter.Clear();
        }

        Log.Information("Control remoto: se cambió el PIN de músicos");
        return MusicianPin;
    }

    /// <summary>A new PIN for the OBS / vMix addresses only; the phone's is left as it is.</summary>
    public string ChangeObsPin()
    {
        lock (_limiterLock)
        {
            do { ObsPin = RemotePin.Generate(ObsPin); } while (ObsPin == Pin || ObsPin == MusicianPin);
            _limiter.Clear();
        }

        Log.Information("Control remoto: se cambió el PIN de OBS");
        return ObsPin;
    }

    private static bool Matches(string? candidate, string pin) =>
        !string.IsNullOrEmpty(pin) && string.Equals(candidate, pin, StringComparison.Ordinal);

    /// <summary>Starts listening. Returns false when no port could be opened.</summary>
    public bool Start(int preferredPort, string pin, string obsPin, string musicianPin)
    {
        if (IsRunning)
            return true;

        Pin = pin;
        ObsPin = obsPin;
        MusicianPin = musicianPin;

        // Turning the remote off and on again is the way out for a volunteer
        // who locked their own phone out: it hands out a new PIN anyway.
        lock (_limiterLock)
            _limiter.Clear();

        // If the preferred port is taken (another copy, another program),
        // walk a few up rather than failing outright.
        for (var port = preferredPort; port < preferredPort + 10; port++)
        {
            try
            {
                var listener = new TcpListener(IPAddress.Any, port);
                listener.Start();
                _listener = listener;
                Port = port;
                break;
            }
            catch (SocketException)
            {
                // Puerto ocupado: probamos el siguiente.
            }
        }

        if (_listener is null)
        {
            Log.Error("No se pudo abrir ningún puerto para el control remoto desde {Port}", preferredPort);
            return false;
        }

        _cancellation = new CancellationTokenSource();
        _ = AcceptLoopAsync(_listener, _cancellation.Token);
        Log.Information("Control remoto escuchando en {Address}", Address);
        return true;
    }

    public void Stop()
    {
        _cancellation?.Cancel();
        try { _listener?.Stop(); } catch { /* ignore */ }
        _listener = null;
        _cancellation?.Dispose();
        _cancellation = null;
        Log.Information("Control remoto detenido");
    }

    public void Dispose() => Stop();

    private async Task AcceptLoopAsync(TcpListener listener, CancellationToken cancellation)
    {
        while (!cancellation.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await listener.AcceptTcpClientAsync(cancellation);
            }
            catch (Exception) when (cancellation.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                Log.Debug(ex, "Fallo al aceptar una conexión del control remoto");
                continue;
            }

            // One request per connection keeps the parser honest; phones poll
            // often but each poll is tiny.
            var address = (client.Client.RemoteEndPoint as IPEndPoint)?.Address ?? IPAddress.None;
            if (!_connections.TryEnter(address))
            {
                client.Dispose();
                continue;
            }

            _ = HandleAsync(client, address, cancellation);
        }
    }

    private async Task HandleAsync(TcpClient client, IPAddress address, CancellationToken cancellation)
    {
        try
        {
            using (client)
            {
                // Wrong PINs are counted per phone, so the address has to come
                // from the socket: anything the request itself claims could be
                // made up by whoever is guessing.
                var caller = address.ToString();

                await using var stream = client.GetStream();

                HttpRequest? request;
                using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
                {
                    // «ReceiveTimeout» does nothing for asynchronous reads.
                    deadline.CancelAfter(RequestDeadline);
                    request = await HttpRequestReader.ReadAsync(stream, deadline.Token);
                }

                if (request is null)
                    return;

                if (!RequestGuard.IsAllowedHost(request.Host, _machineNames)
                    || !RequestGuard.IsSameOrigin(request.Origin, request.Host))
                {
                    Log.Debug("Control remoto: pedido rechazado (Host {Host}, Origin {Origin})", request.Host, request.Origin);
                    await WriteAsync(stream, 403, "text/plain; charset=utf-8",
                        "Dirección no permitida: entrá por la IP o por el nombre de la PC.", cancellation);
                    return;
                }

                await RespondAsync(stream, request, caller, cancellation);
            }
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "Error atendiendo una petición del control remoto");
        }
        finally
        {
            _connections.Leave(address);
        }
    }

    /// <summary>The names this PC goes by (the NetBIOS one is cut at 15 letters).</summary>
    private static string[] MachineNames()
    {
        try
        {
            return [Environment.MachineName, Dns.GetHostName()];
        }
        catch (SocketException)
        {
            return [Environment.MachineName];
        }
    }

    private async Task RespondAsync(
        NetworkStream stream, HttpRequest request, string caller, CancellationToken cancellation)
    {
        var (method, target, range, body) = (request.Method, request.Target, request.Range, request.Body);
        var path = target.Split('?')[0];

        if (method == "GET" && path is "/" or "/index.html")
        {
            await WriteAsync(stream, 200, "text/html; charset=utf-8", RemotePage.Html, cancellation);
            return;
        }

        if (method == "GET" && path == "/musicos")
        {
            await WriteAsync(stream, 200, "text/html; charset=utf-8", MusicianPage.Html, cancellation);
            return;
        }

        // The streaming page and its data. It is the same PIN, carried in the
        // URL the operator copies into OBS, because a Browser Source has
        // nowhere to type one.
        // The same page at four addresses: everything, or only the Bible, the
        // songs or the announcements (the page reads which from its own address).
        if (method == "GET" && OutputChannels.FromPath(path) is not null)
        {
            await WriteAsync(stream, 200, "text/html; charset=utf-8", OutputPage.Html, cancellation);
            return;
        }

        if (path == "/api/output" && method == "GET")
        {
            var check = CheckPin(QueryValue(target, "pin"), caller, stream: true);
            if (!check.Ok)
            {
                await WriteDeniedAsync(stream, check, cancellation);
                return;
            }

            var channel = OutputChannels.FromName(QueryValue(target, "canal"));
            var output = await OnUiThread(() => _host.GetOutput(channel));
            await WriteAsync(stream, 200, "application/json; charset=utf-8",
                JsonSerializer.Serialize(output, Json), cancellation);
            return;
        }

        // A picture or video of the library for the announcements page. Like the
        // posters, it is asked for by id: the path is found on this side, and only
        // images and videos of the library can be fetched.
        if (path == "/api/media" && method == "GET")
        {
            var check = CheckPin(QueryValue(target, "pin"), caller, stream: true);
            if (!check.Ok)
            {
                await WriteDeniedAsync(stream, check, cancellation);
                return;
            }

            if (!int.TryParse(QueryValue(target, "id"), out var mediaId))
            {
                await WriteAsync(stream, 400, "application/json", """{"error":"id"}""", cancellation);
                return;
            }

            var file = await OnUiThread(() => _host.GetMediaFile(mediaId));
            if (file is null)
            {
                await WriteAsync(stream, 404, "text/plain", "No encontrado", cancellation);
                return;
            }

            await WriteFileAsync(stream, file, range, cancellation);
            return;
        }

        // The fixed background of a layer of the stream. Only the file saved in
        // that layer's style can be fetched: the request names a layer, never a path.
        if (path == "/api/fondo" && method == "GET")
        {
            var check = CheckPin(QueryValue(target, "pin"), caller, stream: true);
            if (!check.Ok)
            {
                await WriteDeniedAsync(stream, check, cancellation);
                return;
            }

            var channel = OutputChannels.FromName(QueryValue(target, "canal"));
            var file = await OnUiThread(() => _host.GetBackgroundFile(channel));
            if (file is null)
            {
                await WriteAsync(stream, 404, "text/plain", "No encontrado", cancellation);
                return;
            }

            await WriteFileAsync(stream, file, range, cancellation);
            return;
        }

        // The picture or video behind the countdown, when it carries one. The
        // request names nothing: only the file chosen on the computer comes out.
        if (path == "/api/cuenta-fondo" && method == "GET")
        {
            var check = CheckPin(QueryValue(target, "pin"), caller, stream: true);
            if (!check.Ok)
            {
                await WriteDeniedAsync(stream, check, cancellation);
                return;
            }

            var file = await OnUiThread(() => _host.GetCountdownBackdropFile());
            if (file is null)
            {
                await WriteAsync(stream, 404, "text/plain", "No encontrado", cancellation);
                return;
            }

            await WriteFileAsync(stream, file, range, cancellation);
            return;
        }

        // The picture or video of the name plate on the screen. The request
        // names nothing: only the current plate's own file can come out.
        if (path == "/api/placa" && method == "GET")
        {
            var check = CheckPin(QueryValue(target, "pin"), caller, stream: true);
            if (!check.Ok)
            {
                await WriteDeniedAsync(stream, check, cancellation);
                return;
            }

            var file = await OnUiThread(() => _host.GetNamePlateFile());
            if (file is null)
            {
                await WriteAsync(stream, 404, "text/plain", "No encontrado", cancellation);
                return;
            }

            await WriteFileAsync(stream, file, range, cancellation);
            return;
        }

        // A light «is my PIN still good?» for the phone: no state is built and the
        // UI thread is not touched, so it can be asked every few minutes.
        if (path == "/api/pin" && method == "GET")
        {
            var check = CheckPin(QueryValue(target, "pin"), caller);
            if (!check.Ok)
            {
                await WriteDeniedAsync(stream, check, cancellation);
                return;
            }

            await WriteAsync(stream, 200, "application/json", """{"ok":true}""", cancellation);
            return;
        }

        if (path == "/api/state" && method == "GET")
        {
            var check = CheckPin(QueryValue(target, "pin"), caller);
            if (!check.Ok)
            {
                await WriteDeniedAsync(stream, check, cancellation);
                return;
            }

            var state = await OnUiThread(() => _host.GetState());
            await WriteAsync(stream, 200, "application/json; charset=utf-8",
                JsonSerializer.Serialize(state, Json), cancellation);
            return;
        }

        if (path == "/api/musicos" && method == "GET")
        {
            var check = CheckMusicianPin(QueryValue(target, "pin"), caller);
            if (!check.Ok)
            {
                await WriteDeniedAsync(stream, check, cancellation);
                return;
            }

            var chart = await OnUiThread(() => _host.GetMusicianChart());
            await WriteAsync(stream, 200, "application/json; charset=utf-8",
                JsonSerializer.Serialize(chart, Json), cancellation);
            return;
        }

        if (path == "/api/acorde" && method == "GET")
        {
            var check = CheckMusicianPin(QueryValue(target, "pin"), caller);
            if (!check.Ok)
            {
                await WriteDeniedAsync(stream, check, cancellation);
                return;
            }

            var file = ChordImagePath(
                QueryValue(target, "chord"),
                QueryValue(target, "instrument"));
            if (file is null)
            {
                await WriteAsync(stream, 404, "text/plain", "No encontrado", cancellation);
                return;
            }

            await WriteFileAsync(stream, file, range, cancellation);
            return;
        }

        // The pictures and videos of the library, to choose a background or an
        // announcement from the phone. Names and ids only: the posters come one by
        // one from /api/thumb.
        if (path == "/api/medias" && method == "GET")
        {
            var check = CheckPin(QueryValue(target, "pin"), caller);
            if (!check.Ok)
            {
                await WriteDeniedAsync(stream, check, cancellation);
                return;
            }

            var list = await OnUiThread(() => _host.GetMediaList());
            await WriteAsync(stream, 200, "application/json; charset=utf-8",
                JsonSerializer.Serialize(list, Json), cancellation);
            return;
        }

        if (path == "/api/search" && method == "GET")
        {
            var check = CheckPin(QueryValue(target, "pin"), caller);
            if (!check.Ok)
            {
                await WriteDeniedAsync(stream, check, cancellation);
                return;
            }

            var query = QueryValue(target, "q") ?? string.Empty;
            // One search at a time, and behind the operator's own clicks and keys:
            // it goes through every Bible on the UI thread.
            var (ran, hits) = await _searches.RunAsync(
                caller, () => OnUiThread(() => _host.Search(query), DispatcherPriority.Background), cancellation);
            if (!ran)
            {
                await WriteAsync(stream, 503, "application/json", """{"error":"busy"}""", cancellation);
                return;
            }

            await WriteAsync(stream, 200, "application/json; charset=utf-8",
                JsonSerializer.Serialize(hits, Json), cancellation);
            return;
        }

        // The poster of a page of a presentation. The phone only says which
        // media it wants: the file is found on this side, from the library, and
        // it is the small poster, never the full-size picture.
        if (path == "/api/thumb" && method == "GET")
        {
            var check = CheckPin(QueryValue(target, "pin"), caller);
            if (!check.Ok)
            {
                await WriteDeniedAsync(stream, check, cancellation);
                return;
            }

            if (!int.TryParse(QueryValue(target, "id"), out var mediaId))
            {
                await WriteAsync(stream, 400, "application/json", """{"error":"id"}""", cancellation);
                return;
            }

            var file = await OnUiThread(() => _host.GetThumbnailPath(mediaId));
            if (file is null || !File.Exists(file))
            {
                await WriteAsync(stream, 404, "text/plain", "No encontrado", cancellation);
                return;
            }

            // Read away from the UI thread: it is a file, and the operator is mid-service.
            byte[] bytes;
            try
            {
                bytes = await File.ReadAllBytesAsync(file, cancellation);
            }
            catch (IOException)
            {
                await WriteAsync(stream, 404, "text/plain", "No encontrado", cancellation);
                return;
            }

            await WriteBytesAsync(stream, "image/png", bytes, cancellation);
            return;
        }

        if (path == "/api/cmd" && method == "POST")
        {
            if (!RequestGuard.IsJson(request.ContentType))
            {
                await WriteAsync(stream, 415, "application/json", """{"error":"type"}""", cancellation);
                return;
            }

            Command? command = null;
            try
            {
                command = JsonSerializer.Deserialize<Command>(body, Json);
            }
            catch (JsonException)
            {
                // Cuerpo ilegible: se responde 400 abajo.
            }

            if (command is null)
            {
                await WriteAsync(stream, 400, "application/json", """{"error":"body"}""", cancellation);
                return;
            }

            var check = CheckPin(command.Pin, caller);
            if (!check.Ok)
            {
                await WriteDeniedAsync(stream, check, cancellation);
                return;
            }

            var state = await OnUiThread(() =>
            {
                _host.Execute(command.Action ?? string.Empty, command.Index);
                return _host.GetState();
            });

            await WriteAsync(stream, 200, "application/json; charset=utf-8",
                JsonSerializer.Serialize(state, Json), cancellation);
            return;
        }

        await WriteAsync(stream, 404, "text/plain", "No encontrado", cancellation);
    }

    private sealed record Command(string? Pin, string? Action, int? Index);

    /// <summary>
    /// Checks the PIN and keeps score. A phone that keeps missing is turned
    /// away for a few minutes, which is what stops someone on the church wifi
    /// from walking through all ten thousand combinations.
    /// </summary>
    private PinCheck CheckPin(string? candidate, string caller, bool stream = false)
    {
        var now = DateTimeOffset.UtcNow;

        lock (_limiterLock)
        {
            if (_limiter.RetryAfter(caller, now, candidate) is { } wait)
                return new PinCheck(false, (int)Math.Ceiling(wait.TotalSeconds));

            // Constant-time-ish comparison; the PIN is short and the network is local.
            var phone = Matches(candidate, Pin);
            if (phone || (stream && Matches(candidate, ObsPin)))
            {
                // Only the phone's PIN wipes the misses: the OBS one must not
                // buy more guesses at it.
                _limiter.RecordSuccess(caller, candidate!, forgetFailures: phone);
                return new PinCheck(true, 0);
            }

            _limiter.RecordFailure(caller, candidate, now);

            if (_limiter.RetryAfter(caller, now, candidate) is { } lockout)
            {
                Log.Warning(
                    "Control remoto: demasiados PIN equivocados (el último, de {Caller}); se rechazan por {Minutes} minutos",
                    caller, Math.Ceiling(lockout.TotalMinutes));
                return new PinCheck(false, (int)Math.Ceiling(lockout.TotalSeconds));
            }

            return new PinCheck(false, 0);
        }
    }

    private PinCheck CheckMusicianPin(string? candidate, string caller)
    {
        var now = DateTimeOffset.UtcNow;

        lock (_limiterLock)
        {
            if (_limiter.RetryAfter(caller, now, candidate) is { } wait)
                return new PinCheck(false, (int)Math.Ceiling(wait.TotalSeconds));

            if (Matches(candidate, MusicianPin))
            {
                _limiter.RecordSuccess(caller, candidate!, forgetFailures: true);
                return new PinCheck(true, 0);
            }

            _limiter.RecordFailure(caller, candidate, now);
            return new PinCheck(false, 0);
        }
    }

    /// <summary>A wrong PIN (<c>RetryAfterSeconds</c> 0) or a client serving its wait.</summary>
    private readonly record struct PinCheck(bool Ok, int RetryAfterSeconds);

    private static Task WriteDeniedAsync(NetworkStream stream, PinCheck check, CancellationToken cancellation) =>
        check.RetryAfterSeconds > 0
            ? WriteAsync(stream, 429, "application/json",
                $$"""{"error":"lockout","retryAfter":{{check.RetryAfterSeconds}}}""", cancellation,
                $"Retry-After: {check.RetryAfterSeconds}\r\n")
            : WriteAsync(stream, 403, "application/json", """{"error":"pin"}""", cancellation);

    private static string? QueryValue(string target, string key)
    {
        var split = target.Split('?', 2);
        if (split.Length < 2)
            return null;

        foreach (var pair in split[1].Split('&'))
        {
            var kv = pair.Split('=', 2);
            if (kv.Length == 2 && kv[0] == key)
                return Uri.UnescapeDataString(kv[1]);
        }

        return null;
    }

    private static readonly IReadOnlyDictionary<string, string> FlatToSharp = new Dictionary<string, string>
    {
        ["Db"] = "C#",
        ["Eb"] = "D#",
        ["Fb"] = "E",
        ["Gb"] = "F#",
        ["Ab"] = "G#",
        ["Bb"] = "A#",
        ["Cb"] = "B",
    };

    private static string? ChordImagePath(string? chord, string? instrument)
    {
        var root = chord?.Split('/', 2)[0].Trim();
        if (!ChordParser.IsChord(root))
            return null;

        var instrumentLetter = instrument?.ToLowerInvariant() switch
        {
            "guitar" => "g",
            "piano" => "p",
            "cuatro" => "c",
            _ => null,
        };
        if (instrumentLetter is null)
            return null;

        var match = System.Text.RegularExpressions.Regex.Match(
            root!,
            @"^(?<note>[A-G](?:#|b)?)(?<quality>.*)$",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (!match.Success)
            return null;

        var note = match.Groups["note"].Value;
        var quality = match.Groups["quality"].Value;
        if (FlatToSharp.TryGetValue(Capitalize(note), out var sharp))
            note = sharp;

        var normalized = note.ToLowerInvariant()
            .Replace("#", "s")
            + quality.ToLowerInvariant();
        var directory = Path.Combine(AppContext.BaseDirectory, "Assets", "chords");
        var canonical = Path.Combine(directory, $"{normalized}_{instrumentLetter}.png");
        if (File.Exists(canonical))
            return canonical;

        var legacy = Path.Combine(directory, $"{normalized}_{instrumentLetter}.fw.png");
        return File.Exists(legacy) ? legacy : null;
    }

    private static string Capitalize(string value) =>
        value.Length == 0
            ? value
            : char.ToUpperInvariant(value[0]) + value[1..];

    /// <summary>
    /// The view model lives on the UI thread; every call hops onto it. Without
    /// a WPF application around (tests) the call runs where it stands.
    /// </summary>
    private static Task<T> OnUiThread<T>(Func<T> function, DispatcherPriority priority = DispatcherPriority.Normal) =>
        Application.Current?.Dispatcher is { } dispatcher
            ? dispatcher.InvokeAsync(function, priority).Task
            : Task.FromResult(function());

    private static async Task WriteAsync(
        NetworkStream stream, int status, string contentType, string content, CancellationToken cancellation,
        string? extraHeaders = null)
    {
        var payload = Encoding.UTF8.GetBytes(content);
        var reason = status switch
        {
            200 => "OK",
            400 => "Bad Request",
            403 => "Forbidden",
            415 => "Unsupported Media Type",
            503 => "Service Unavailable",
            429 => "Too Many Requests",
            _ => "Not Found",
        };

        var header = Encoding.ASCII.GetBytes(
            $"HTTP/1.1 {status} {reason}\r\n"
            + $"Content-Type: {contentType}\r\n"
            + $"Content-Length: {payload.Length}\r\n"
            + "Cache-Control: no-store\r\n"
            + extraHeaders
            + "Connection: close\r\n\r\n");

        await SendAsync(stream, header, cancellation);
        await SendAsync(stream, payload, cancellation);
    }

    /// <summary>
    /// Writes in pieces, each with its own deadline: a receiver that stops
    /// taking them is let go («SendTimeout» does nothing for asynchronous writes).
    /// </summary>
    private static async Task SendAsync(NetworkStream stream, ReadOnlyMemory<byte> data, CancellationToken cancellation)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        while (data.Length > 0)
        {
            var piece = data[..Math.Min(data.Length, SendPiece)];
            deadline.CancelAfter(SendDeadline);
            await stream.WriteAsync(piece, deadline.Token);
            data = data[piece.Length..];
        }
    }

    /// <summary>
    /// A file, whole or the piece a browser asked for with «Range». A video
    /// needs it to start from the middle and to loop; without it the player in
    /// OBS plays once and stops. The file is sent in pieces, never read whole
    /// into memory (a video can be hundreds of megabytes).
    /// </summary>
    private static async Task WriteFileAsync(NetworkStream stream, string path, string? rangeHeader, CancellationToken cancellation)
    {
        FileStream file;
        try
        {
            file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 81920, useAsync: true);
        }
        catch (IOException)
        {
            await WriteAsync(stream, 404, "text/plain", "No encontrado", cancellation);
            return;
        }

        await using (file)
        {
            var length = file.Length;
            if (ByteRange.IsPastTheEnd(rangeHeader, length))
            {
                var refusal = Encoding.ASCII.GetBytes(
                    "HTTP/1.1 416 Range Not Satisfiable\r\n"
                    + $"Content-Range: bytes */{length}\r\n"
                    + "Content-Length: 0\r\nConnection: close\r\n\r\n");
                await SendAsync(stream, refusal, cancellation);
                return;
            }

            var range = ByteRange.Parse(rangeHeader, length);
            var start = range?.Start ?? 0;
            var end = range?.End ?? length - 1;
            var count = length == 0 ? 0 : end - start + 1;

            var header = new StringBuilder()
                .Append(range is null ? "HTTP/1.1 200 OK\r\n" : "HTTP/1.1 206 Partial Content\r\n")
                .Append($"Content-Type: {ContentTypeOf(path)}\r\n")
                .Append($"Content-Length: {count}\r\n")
                .Append("Accept-Ranges: bytes\r\n")
                .Append("Cache-Control: private, max-age=60\r\n");
            if (range is not null)
                header.Append($"Content-Range: bytes {start}-{end}/{length}\r\n");
            header.Append("Connection: close\r\n\r\n");
            await SendAsync(stream, Encoding.ASCII.GetBytes(header.ToString()), cancellation);

            file.Seek(start, SeekOrigin.Begin);
            var buffer = new byte[81920];
            var left = count;
            while (left > 0)
            {
                var read = await file.ReadAsync(buffer.AsMemory(0, (int)Math.Min(buffer.Length, left)), cancellation);
                if (read == 0)
                    break;

                // The player closes the connection whenever it has what it wanted
                // (every seek): that surfaces as an error here, handled by the caller.
                await SendAsync(stream, buffer.AsMemory(0, read), cancellation);
                left -= read;
            }
        }
    }

    private static string ContentTypeOf(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".bmp" => "image/bmp",
        ".mp4" or ".m4v" => "video/mp4",
        ".webm" => "video/webm",
        ".mov" => "video/quicktime",
        _ => "application/octet-stream",
    };

    /// <summary>
    /// A picture. Unlike the data routes it may be kept by the phone for an
    /// hour (<c>private</c>: not by anything in between): a page does not
    /// change, and the phone asks for the same few posters over and over.
    /// </summary>
    private static async Task WriteBytesAsync(
        NetworkStream stream, string contentType, byte[] payload, CancellationToken cancellation)
    {
        var header = Encoding.ASCII.GetBytes(
            "HTTP/1.1 200 OK\r\n"
            + $"Content-Type: {contentType}\r\n"
            + $"Content-Length: {payload.Length}\r\n"
            + "Cache-Control: private, max-age=3600\r\n"
            + "Connection: close\r\n\r\n");

        await SendAsync(stream, header, cancellation);
        await SendAsync(stream, payload, cancellation);
    }

    /// <summary>
    /// The machine's address on the church network. Picks an up, non-loopback
    /// interface with a gateway, so a virtual adapter (Docker, WSL, a VPN)
    /// doesn't get shown as the address to type.
    /// </summary>
    public static string LocalAddress()
    {
        try
        {
            var candidates = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up)
                .Where(n => n.NetworkInterfaceType is NetworkInterfaceType.Ethernet
                        or NetworkInterfaceType.Wireless80211)
                .Select(n => n.GetIPProperties())
                .Where(p => p.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork))
                .SelectMany(p => p.UnicastAddresses)
                .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
                .Select(a => a.Address.ToString())
                .ToList();

            return candidates.FirstOrDefault() ?? "127.0.0.1";
        }
        catch (NetworkInformationException ex)
        {
            Log.Debug(ex, "No se pudo determinar la dirección de red local");
            return "127.0.0.1";
        }
    }
}
