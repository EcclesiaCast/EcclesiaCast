using System.IO;
using EcclesiaCast.Presentation.Platform;
using Serilog;
using Windows.Media.Control;

namespace EcclesiaCast.Platform.Windows;

/// <summary>
/// What is playing on the computer, from the media controls of Windows, so it
/// needs no Spotify account and no Spotify code. The same reading the WPF
/// program's player does (App/Controls/SystemMediaPlayer), for a screen that
/// is not WPF's. The buttons go to the player shown; with none, or one that
/// does not take them, they go out as media keys.
/// </summary>
public sealed class WindowsNowPlaying : INowPlaying
{
    private readonly object _gate = new();
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _session;
    private bool _started;

    /// <summary>A cover that takes long must not put the song before over the one that plays now.</summary>
    private readonly NewestAnswer _reads = new();

    /// <summary>Bumped on every start and stop, so a slow answer from Windows is ignored when it is stale.</summary>
    private int _generation;

    public event EventHandler? Changed;

    public PlayingTrack? Track { get; private set; }

    public void Start()
    {
        lock (_gate)
        {
            if (_started)
                return;
            _started = true;
        }

        _ = StartAsync(++_generation);
    }

    public void Stop()
    {
        lock (_gate)
        {
            _generation++;
            _started = false;
            if (_manager is { } manager)
                manager.CurrentSessionChanged -= OnCurrentSessionChanged;
            _manager = null;
            Attach(null);
        }
    }

    public PlayingProgress? Progress()
    {
        GlobalSystemMediaTransportControlsSession? session;
        lock (_gate)
            session = _session;
        if (session is null)
            return null;

        try
        {
            var info = session.GetPlaybackInfo();
            var playing = info.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            var timeline = session.GetTimelineProperties();

            var length = timeline.EndTime - timeline.StartTime;
            if (length <= TimeSpan.Zero)
                return new PlayingProgress(TimeSpan.Zero, TimeSpan.Zero, playing);

            // Windows reports the position only when it changes: while it plays, it is worked out.
            var position = timeline.Position;
            if (playing)
                position += (DateTimeOffset.UtcNow - timeline.LastUpdatedTime) * (info.PlaybackRate ?? 1.0);
            return new PlayingProgress(
                TimeSpan.FromTicks(Math.Clamp(position.Ticks, 0, length.Ticks)), length, playing);
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo leer el avance de lo que suena");
            return null;
        }
    }

    public Task PreviousAsync() => DoAsync(s => s.TrySkipPreviousAsync().AsTask(), MediaKey.PreviousTrack);

    public Task PlayPauseAsync() => DoAsync(s => s.TryTogglePlayPauseAsync().AsTask(), MediaKey.PlayPause);

    public Task NextAsync() => DoAsync(s => s.TrySkipNextAsync().AsTask(), MediaKey.NextTrack);

    public void ChangeVolume(ComputerVolume change) => MediaKeys.Send(change switch
    {
        ComputerVolume.Down => MediaKey.VolumeDown,
        ComputerVolume.Up => MediaKey.VolumeUp,
        _ => MediaKey.Mute,
    });

    /// <summary>«Spotify.exe» → «Spotify»; the Store's «SpotifyAB.SpotifyMusic_xyz!Spotify» → «Spotify».</summary>
    internal static string AppName(string? appId)
    {
        if (string.IsNullOrWhiteSpace(appId))
            return string.Empty;

        var name = appId[(appId.LastIndexOf('!') + 1)..];
        return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
    }

    private async Task StartAsync(int generation)
    {
        try
        {
            var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            lock (_gate)
            {
                if (generation != _generation)
                    return;

                _manager = manager;
                manager.CurrentSessionChanged += OnCurrentSessionChanged;
                Attach(manager.GetCurrentSession());
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo leer lo que suena en la computadora");
        }
    }

    private void OnCurrentSessionChanged(GlobalSystemMediaTransportControlsSessionManager sender, object args)
    {
        try
        {
            lock (_gate)
            {
                if (ReferenceEquals(sender, _manager))
                    Attach(sender.GetCurrentSession());
            }
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo cambiar de reproductor");
        }
    }

    /// <summary>Called with the gate held.</summary>
    private void Attach(GlobalSystemMediaTransportControlsSession? session)
    {
        if (_session is { } old)
        {
            old.MediaPropertiesChanged -= OnSessionChanged;
            old.PlaybackInfoChanged -= OnSessionChanged;
            old.TimelinePropertiesChanged -= OnSessionChanged;
        }

        _session = session;
        Track = null;
        if (session is not null)
        {
            session.MediaPropertiesChanged += OnSessionChanged;
            session.PlaybackInfoChanged += OnSessionChanged;
            session.TimelinePropertiesChanged += OnSessionChanged;
            _ = ReadTrackAsync(session);
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnSessionChanged(GlobalSystemMediaTransportControlsSession sender, object args) =>
        _ = ReadTrackAsync(sender);

    private async Task ReadTrackAsync(GlobalSystemMediaTransportControlsSession session)
    {
        int read;
        lock (_gate)
            read = _reads.Ask();

        try
        {
            var properties = await session.TryGetMediaPropertiesAsync();
            var cover = await ReadCoverAsync(properties);
            lock (_gate)
            {
                if (!ReferenceEquals(_session, session) || !_reads.Accept(read))
                    return;

                Track = new PlayingTrack(
                    properties.Title ?? string.Empty, properties.Artist ?? string.Empty,
                    AppName(session.SourceAppUserModelId), cover);
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            // A player that closes in the middle of the question: the next change redraws.
            Log.Debug(ex, "No se pudieron leer los datos de lo que suena");
        }
    }

    private static async Task<byte[]?> ReadCoverAsync(GlobalSystemMediaTransportControlsSessionMediaProperties properties)
    {
        if (properties.Thumbnail is not { } reference)
            return null;

        try
        {
            using var source = await reference.OpenReadAsync();
            using var stream = source.AsStreamForRead();
            using var copy = new MemoryStream();
            await stream.CopyToAsync(copy);
            return copy.ToArray();
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo leer la carátula");
            return null;
        }
    }

    /// <summary>The command goes to the player shown; with none, it goes out as a media key.</summary>
    private async Task DoAsync(Func<GlobalSystemMediaTransportControlsSession, Task<bool>> command, MediaKey fallback)
    {
        try
        {
            GlobalSystemMediaTransportControlsSession? session;
            lock (_gate)
                session = _session;
            if (session is not null && await command(session))
                return;
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "El reproductor no aceptó el botón");
        }

        MediaKeys.Send(fallback);
    }
}
