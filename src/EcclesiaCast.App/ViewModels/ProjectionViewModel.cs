using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.App.ViewModels;

/// <summary>
/// Bindable mirror of <see cref="IPresentationService"/>. The output window
/// and the operator's Live preview both bind to this single instance, so
/// they can never disagree about what is on the projector.
/// </summary>
public sealed partial class ProjectionViewModel : ObservableObject
{
    [ObservableProperty]
    private SlideContent? _slide;

    [ObservableProperty]
    private OutputState _state;

    [ObservableProperty]
    private string? _overlay;

    /// <summary>The name plate on the screen («lower third»), or null.</summary>
    [ObservableProperty]
    private NamePlate? _namePlate;

    [ObservableProperty]
    private HighlightSet _highlight = HighlightSet.None;

    [ObservableProperty]
    private EcclesiaCast.Core.Media.MediaItem? _background;

    /// <summary>
    /// How blurred the background is right now, 0–100. It lives here rather
    /// than only on the media item so the operator can turn the dial mid-song
    /// and see both previews and the projector follow immediately.
    /// </summary>
    [ObservableProperty]
    private double _backgroundBlur;

    /// <summary>
    /// Brightness of the media on screen, −100 (darker) to +100 (lighter):
    /// the «Brillo» of the rule of its tab, set by the main window (which
    /// reads the settings), drawn as a veil over the media and under the text.
    /// </summary>
    [ObservableProperty]
    private double _backgroundBrightness;

    /// <summary>
    /// The picture the projector is drawing right now, shared with the
    /// operator's Live panel so the video moves there too. Null for images,
    /// for YouTube and when nothing is playing.
    /// </summary>
    [ObservableProperty]
    private System.Windows.Media.ImageSource? _liveFrame;

    /// <summary>The moving picture of a video logo, for the operator's Live panel (it was black there).</summary>
    [ObservableProperty]
    private System.Windows.Media.ImageSource? _liveLogoFrame;

    /// <summary>
    /// The background the PREVIEW draws behind the next slide: the live one,
    /// unless it is a foreground announcement, which the next slide takes off.
    /// </summary>
    [ObservableProperty]
    private EcclesiaCast.Core.Media.MediaItem? _previewBackground;

    /// <summary>What fills the screen behind <see cref="PreviewBackground"/>.</summary>
    [ObservableProperty]
    private EcclesiaCast.Core.Media.MediaItem? _previewBackgroundFill;

    /// <summary>What fills the screen behind a framed background.</summary>
    [ObservableProperty]
    private EcclesiaCast.Core.Media.MediaItem? _backgroundFill;

    /// <summary>Notes for the platform, shown only on the stage display.</summary>
    [ObservableProperty]
    private string? _stageNotes;

    /// <summary>
    /// Typeface and size of the lower-third announcement. They come from the
    /// operator's choice (the Aviso al pie tab), not from the presentation
    /// service, so <see cref="Sync"/> leaves them alone.
    /// </summary>
    [ObservableProperty]
    private string _overlayFontFamily = OverlayStyle.DefaultFont;

    [ObservableProperty]
    private double _overlayFontSize = OverlayStyle.DefaultSize;

    /// <summary>The countdown running before the service, if any.</summary>
    [ObservableProperty]
    private Countdown? _countdown;

    /// <summary>The logo the Logo state shows right now.</summary>
    [ObservableProperty]
    private EcclesiaCast.Core.Logos.Logo? _activeLogo;

    /// <summary>
    /// The slide after the live one. The stage display shows it so the singers
    /// know what is coming; the operator sets it as the grid moves.
    /// </summary>
    [ObservableProperty]
    private SlideContent? _nextSlide;

    /// <summary>Label of the live slide ("Coro", "3:16"), for the stage display.</summary>
    [ObservableProperty]
    private string? _slideLabel;

    /// <summary>
    /// The service stopwatch and the timer of the section that is running.
    /// Kept here so the stage screen and its copy in the operator's preview
    /// read the same time as the Tiempos tab that sets them.
    /// </summary>
    public EcclesiaCast.Core.Timing.MeetingClocks Clocks { get; }

    public ProjectionViewModel(IPresentationService presentation, EcclesiaCast.Core.Timing.MeetingClocks clocks)
    {
        Clocks = clocks;
        presentation.Changed += (_, _) => Sync(presentation);
        Sync(presentation);
    }

    private EcclesiaCast.Core.Media.MediaTransition _pendingTransition;

    private TimeSpan _pendingTransitionLength;

    /// <summary>
    /// The next change of background is a step of a carrusel and is animated
    /// this way (<see cref="EcclesiaCast.Core.Media.MediaTransition.None"/>
    /// with zero clears it: any other change keeps the usual fade).
    /// </summary>
    public void PrepareMediaTransition(EcclesiaCast.Core.Media.MediaTransition transition, TimeSpan length)
    {
        _pendingTransition = transition;
        _pendingTransitionLength = length;
    }

    /// <summary>
    /// Raised right before <see cref="Background"/> changes for a step of a
    /// carrusel, while everything bound still shows the old media: the output
    /// window takes its picture of the screen now, to animate it away.
    /// </summary>
    public event EventHandler<MediaTransitionEventArgs>? MediaTransitionStarting;

    private void Sync(IPresentationService presentation)
    {
        if (!ReferenceEquals(presentation.Background, Background) && presentation.Background is not null
            && Background is not null && _pendingTransitionLength > TimeSpan.Zero)
        {
            var transition = new MediaTransitionEventArgs(_pendingTransition, _pendingTransitionLength, presentation.Background);
            _pendingTransitionLength = TimeSpan.Zero;
            MediaTransitionStarting?.Invoke(this, transition);
        }

        Slide = presentation.CurrentSlide;
        State = presentation.State;
        Overlay = presentation.OverlayMessage;
        // A plate «sólo en la transmisión» stays off the projector (and so off LIVE).
        NamePlate = presentation.NamePlate is { OnProjector: true } plate ? plate : null;
        Highlight = presentation.Highlight;
        Background = presentation.Background;
        BackgroundBlur = presentation.Background?.Blur ?? 0;
        BackgroundFill = presentation.BackgroundFill;
        PreviewBackground = NextSlideBackground.Resolve(presentation.Background);
        PreviewBackgroundFill = PreviewBackground is null ? null : presentation.BackgroundFill;
        ActiveLogo = presentation.ActiveLogo;
        Countdown = presentation.Countdown;
        StageNotes = presentation.StageNotes;
    }
}

/// <summary>A step of a carrusel: how the screen goes to <see cref="Next"/>, and for how long.</summary>
public sealed class MediaTransitionEventArgs(
    EcclesiaCast.Core.Media.MediaTransition transition,
    TimeSpan length,
    EcclesiaCast.Core.Media.MediaItem next) : EventArgs
{
    public EcclesiaCast.Core.Media.MediaTransition Transition { get; } = transition;

    public TimeSpan Length { get; } = length;

    public EcclesiaCast.Core.Media.MediaItem Next { get; } = next;
}
