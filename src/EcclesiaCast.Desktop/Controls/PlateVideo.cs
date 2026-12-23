using Avalonia.Controls;
using Avalonia.Media;
using EcclesiaCast.Core.Media;
using MediaType = EcclesiaCast.Core.Media.MediaType;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The short video beside a name plate, silent and over and over. The same
/// plate is on the projector, in LIVE, in the multiview and in the designer at
/// once: one player per file decodes it for all of them, and each draws its
/// frames in its own image. (WPF has a <c>MediaElement</c> in each, but those
/// stay in the graphics card; a player of LibVLC copies every frame to memory,
/// measured at a quarter of a core and 170 MB more per view with a 1080p video.)
/// It is apart from the background's player. Only for the screen's thread.
/// </summary>
internal sealed class PlateVideo
{
    private static readonly Dictionary<string, PlateVideo> s_playing = new(StringComparer.Ordinal);

    private readonly string _path;
    private readonly List<Viewer> _viewers = [];
    private IImage? _frame;

    private PlateVideo(string path)
    {
        _path = path;

        // In no window and never seen: it only decodes.
        Surface = new VlcVideoSurface
        {
            HoldFade = TimeSpan.Zero,
            LogName = "Video de la placa", // no se traduce
        };
        Surface.FrameSourceChanged += (_, frame) =>
        {
            _frame = frame;
            foreach (var viewer in _viewers)
                viewer.Image.Source = frame;
        };
        Surface.FrameWritten += (_, _) =>
        {
            foreach (var viewer in _viewers)
                viewer.Image.InvalidateVisual();
        };
    }

    public VlcVideoSurface Surface { get; }

    /// <summary>
    /// Draws the video in <paramref name="image"/> until the viewer is disposed.
    /// The last one to go closes the player.
    /// </summary>
    public static Viewer Watch(string path, string name, Image image, bool paused)
    {
        var opening = !s_playing.TryGetValue(path, out var video);
        if (opening)
            s_playing[path] = video = new PlateVideo(path);

        var viewer = new Viewer(video!, image, paused);
        video!._viewers.Add(viewer);
        image.Source = video._frame;
        video.Wait();
        if (opening)
            video.Surface.Show(new MediaItem
            {
                Id = 1,
                Name = name,
                Type = MediaType.Video,
                Path = path,
                EndBehavior = VideoEndBehavior.Loop,
                Muted = true,
            });
        return viewer;
    }

    /// <summary>Paused only when no one is looking at it.</summary>
    private void Wait() => Surface.SetCovered(_viewers.TrueForAll(v => v.Paused));

    private void Leave(Viewer viewer)
    {
        if (!_viewers.Remove(viewer))
            return;

        viewer.Image.Source = null;
        if (_viewers.Count > 0)
        {
            Wait();
            return;
        }

        s_playing.Remove(_path);
        Surface.Dispose();
    }

    /// <summary>One view of the video.</summary>
    internal sealed class Viewer(PlateVideo video, Image image, bool paused) : IDisposable
    {
        private bool _paused = paused;

        public Image Image { get; } = image;

        public VlcVideoSurface Surface => video.Surface;

        /// <summary>This view is not being seen (the output is off).</summary>
        public bool Paused
        {
            get => _paused;
            set
            {
                _paused = value;
                video.Wait();
            }
        }

        public void Dispose() => video.Leave(this);
    }
}
