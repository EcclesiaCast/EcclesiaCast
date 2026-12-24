using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The small player of what other programs are playing. It listens only while
/// it is on screen (another tab, or the list folded, and it costs one look a
/// second), like WPF's SystemMediaPlayer.
/// </summary>
public sealed partial class NowPlayingPanel : UserControl
{
    private readonly INowPlaying _player;
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private byte[]? _coverShown;
    private bool _listening;

    public NowPlayingPanel(INowPlaying player)
    {
        _player = player;
        InitializeComponent();

        PreviousButton.Click += async (_, _) => await _player.PreviousAsync();
        PlayPauseButton.Click += async (_, _) => await _player.PlayPauseAsync();
        NextButton.Click += async (_, _) => await _player.NextAsync();
        VolumeDownButton.Click += (_, _) => _player.ChangeVolume(ComputerVolume.Down);
        VolumeUpButton.Click += (_, _) => _player.ChangeVolume(ComputerVolume.Up);
        MuteButton.Click += (_, _) => _player.ChangeVolume(ComputerVolume.Mute);
        _clock.Tick += (_, _) => Sync();
        Show();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _player.Changed += OnChanged;
        _clock.Start();
        Sync();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _player.Changed -= OnChanged;
        _clock.Stop();
        Listen(false);
    }

    /// <summary>Starts or stops listening as the panel is seen or not, and moves the progress.</summary>
    internal void Sync()
    {
        Listen(IsEffectivelyVisible);
        if (_listening)
            ShowProgress();
    }

    private void Listen(bool listen)
    {
        if (listen == _listening)
            return;

        _listening = listen;
        if (listen)
        {
            _player.Start();
            Show();
        }
        else
        {
            _player.Stop();
        }
    }

    private void OnChanged(object? sender, EventArgs e) => Dispatcher.UIThread.Post(Show);

    private void Show()
    {
        var track = _player.Track;
        TrackTitle.Text = track is null ? Textos.Musica_Sonando_Nada
            : string.IsNullOrWhiteSpace(track.Title) ? Textos.Musica_Sonando_SinTitulo : track.Title;
        TrackArtist.Text = track is null ? Textos.Musica_Sonando_NadaAyuda : track.Artist;
        TrackSource.Text = track?.Source ?? string.Empty;
        ShowCover(track?.Cover);
        ShowProgress();
    }

    private void ShowCover(byte[]? cover)
    {
        if (ReferenceEquals(cover, _coverShown))
            return;

        _coverShown = cover;
        var old = Cover.Source as Bitmap;
        Cover.Source = Decode(cover);
        old?.Dispose();
    }

    private static Bitmap? Decode(byte[]? cover)
    {
        if (cover is null)
            return null;

        try
        {
            using var stream = new MemoryStream(cover);
            return Bitmap.DecodeToWidth(stream, 128);
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo leer la carátula");
            return null;
        }
    }

    private void ShowProgress()
    {
        var progress = _player.Progress();
        PlayPauseButton.Content = progress is null ? "⏯" : progress.Playing ? "⏸" : "▶";
        TimeRow.IsVisible = progress is { Length.Ticks: > 0 };
        if (progress is not { Length.Ticks: > 0 })
            return;

        Progress.Value = (double)progress.Position.Ticks / progress.Length.Ticks;
        PositionText.Text = Format(progress.Position);
        TotalText.Text = Format(progress.Length);
    }

    private static string Format(TimeSpan time) =>
        time.TotalHours >= 1 ? time.ToString(@"h\:mm\:ss") : time.ToString(@"m\:ss");
}
