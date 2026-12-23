using EcclesiaCast.Core.Remote;

namespace EcclesiaCast.App.Remote;

/// <summary>
/// One slide as the phone sees it. <paramref name="MediaId"/> is set on the
/// cards of a presentation: the phone draws the page's poster (asking for it
/// by this id) instead of the text.
/// </summary>
public sealed record RemoteSlide(int Index, string Label, string Preview, bool IsLive, int? MediaId = null);

/// <summary>A tab marked as a presentation, which the phone can open on the computer.</summary>
public sealed record RemotePresentation(int Index, string Name, int Pages);

/// <summary>One playlist entry as the phone sees it.</summary>
public sealed record RemotePlaylistItem(int Index, string Caption, string Kind);

/// <summary>
/// One result of the phone's search: a song or a verse. <paramref name="Index"/>
/// is the place in the list the computer kept, which is all the phone sends
/// back to open it.
/// </summary>
public sealed record RemoteHit(int Index, string Kind, string Title, string Detail);

/// <summary>An image or video of the library the phone can put on the screen: <paramref name="Id"/> is all it sends back.</summary>
public sealed record RemoteMedia(int Id, string Name, string Kind, string Tab, bool TabOnTop = false);

/// <summary>«Dividir versículos largos» of the Bible theme in use; sent only while verses are open.</summary>
public sealed record RemoteBibleSplit(bool On, int Chars);

/// <summary>
/// Everything the phone needs to draw itself. Sent as JSON on every poll, so
/// it stays small: slide previews are trimmed and nothing binary travels.
/// </summary>
public sealed record RemoteState(
    bool IsProjecting,
    string OutputState,
    string SlideLabel,
    string LiveText,
    string NextText,
    string Status,
    IReadOnlyList<RemoteSlide> Slides,
    IReadOnlyList<RemotePlaylistItem> Playlist,
    string SongTitle,
    IReadOnlyList<RemotePresentation>? Presentations = null,
    int? LiveMediaId = null,
    int? NextMediaId = null,
    RemoteBibleSplit? BibleSplit = null);

/// <summary>
/// What the phone is allowed to do. Implemented by the operator's view model;
/// the server marshals every call onto the UI thread.
/// </summary>
public interface IRemoteHost
{
    RemoteState GetState();

    /// <summary>
    /// The small poster of a media the library knows, for the pages of a
    /// presentation on the phone; null when there is none. It is the poster
    /// only (never the full-size picture), and the path is never taken from
    /// the request: the phone only names the media by its id.
    /// </summary>
    string? GetThumbnailPath(int mediaId);

    /// <summary>
    /// Songs and Bible verses that match what was typed (the same search as
    /// Ctrl+K, without the media). The list is remembered: the phone opens a
    /// result by its place in it with the <c>hit</c> action.
    /// </summary>
    IReadOnlyList<RemoteHit> Search(string query);

    /// <summary>The pictures and videos of the library (not the pages of a presentation), to pick one from the phone with the <c>media</c> action.</summary>
    IReadOnlyList<RemoteMedia> GetMediaList();

    /// <summary>The words on the projector, for the broadcast page.</summary>
    RemoteOutput GetOutput(OutputChannel channel);

    /// <summary>
    /// A frozen picture of the output window, its longer side no bigger than
    /// <paramref name="maxLongSide"/>; null when there is no window on.
    /// </summary>
    System.Windows.Media.Imaging.BitmapSource? CaptureScreen(int maxLongSide);

    /// <summary>
    /// The file of a picture or video of the library, for the announcements page
    /// of the stream; null when it is not an image or video that exists. The path
    /// is never taken from the request: the page only names the media by its id.
    /// </summary>
    string? GetMediaFile(int mediaId);

    /// <summary>
    /// The fixed picture or video behind the words of one layer of the stream
    /// (the one saved in its style); null when the layer has none or the file is
    /// gone. The path is the one in the saved style, never one taken from the request.
    /// </summary>
    string? GetBackgroundFile(OutputChannel channel);

    /// <summary>
    /// The picture or video of the name plate on the screen, for the stream page;
    /// null when there is no plate, it has none, or a browser cannot show it. The
    /// path is the plate's own, never one taken from the request.
    /// </summary>
    string? GetNamePlateFile();

    /// <summary>
    /// The picture or video behind the countdown on the stream, when the operator
    /// asked for it to carry one; null when it goes transparent. The path is the
    /// one chosen on the computer, never one taken from the request.
    /// </summary>
    string? GetCountdownBackdropFile();

    /// <summary>The pictures and shapes of the slide on the stream, by the key the state gave; a PNG, or null.</summary>
    byte[]? GetElementsPicture(string key);

    /// <summary>Runs one action; <paramref name="index"/> is used by the ones that take a target.</summary>
    void Execute(string action, int? index);
}

/// <summary>
/// What a broadcast page needs to draw the words the congregation is seeing,
/// with no operator interface around them: the text, the way the theme
/// styles it, and the announcements that ride over everything.
///
/// It carries style rather than a picture because that is what a stream
/// wants — clean text over transparency, to sit on top of the camera. The
/// marker-pen highlight goes as [start, length] pairs over each text.
///
/// <paramref name="Style"/> is the layer's own design (null when it follows the
/// projector) and <paramref name="Label"/> the small tag over the plate: the part
/// of a song or the reference of a verse. <paramref name="Blank"/> is true on Clear,
/// Black and Logo, when the layer is emptied whole (its fixed background too). The style travels with the file name of
/// its background, never the full path. <paramref name="CountdownStyle"/> is the look of the
/// countdown while one is up, and <paramref name="CountdownBackdrop"/> («imagen», «video» or empty)
/// says whether it carries a background, asked for at /api/cuenta-fondo.
/// <paramref name="OverlayHidden"/>: the «aviso al pie» is sent only to be measured
/// (the plate sits over it), not drawn: the page of the plates, or the one with
/// everything when its announcements are unticked.
/// <paramref name="Vertical"/>: the stream is 9:16 (tanda T): the page draws everything in a
/// vertical frame, whatever the size OBS gives it.
/// <paramref name="PlateBesideWords"/>: the words are the quick text, which the
/// plate does not hide: they keep to the space above it.
/// </summary>
public sealed record RemoteOutput(
    bool ShowText,
    string MainText,
    string SecondaryText,
    string Caption,
    string Overlay,
    string Countdown,
    string CountdownHeading,
    string FontFamily,
    double FontSize,
    bool Bold,
    bool Italic,
    string Color,
    string OutlineColor,
    double OutlineWidth,
    string AlignH,
    string AlignV,
    IReadOnlyList<int[]> MainMarks,
    IReadOnlyList<int[]> SecondaryMarks,
    RemoteOutputMedia? Media = null,
    BroadcastStyle? Style = null,
    string Label = "",
    bool Blank = false,
    string PlateName = "",
    string PlateRole = "",
    string PlateImage = "",
    string PlateImageKey = "",
    bool PlateImageRight = false,
    string PlateAnimation = "",
    EcclesiaCast.Core.Presentation.NamePlateStyle? PlateStyle = null,
    bool PlateCover = false,
    int PlateCoverMs = 0,
    EcclesiaCast.Core.Remote.BroadcastTransitions? Transitions = null,
    string Layer = "",
    EcclesiaCast.Core.Presentation.CountdownStyle? CountdownStyle = null,
    string CountdownBackdrop = "",
    string CountdownBackdropKey = "",
    bool OverlayHidden = false,
    bool Vertical = false,
    string Qr = "",
    bool PlateBesideWords = false,
    RemoteEmphasis? Emphasis = null,
    string DecorBehind = "",
    string DecorFront = "");

/// <summary>
/// The words of the main text written between asterisks, as [start, length]
/// pairs like the highlight, and how to draw them: <paramref name="Font"/> is
/// the second letter (empty: the same letter, <paramref name="Heavier"/>) and
/// <paramref name="Color"/> theirs (empty: the text's own).
/// </summary>
public sealed record RemoteEmphasis(IReadOnlyList<int[]> Marks, string Font, bool Heavier, string Color);

/// <summary>
/// The picture or video that is alone on the screen, for the announcements page
/// of the stream. <paramref name="Fit"/> is a CSS «object-fit» (the projector's
/// Rellenar, Ajustar and Estirar); the page asks for the file by <paramref name="Id"/>.
/// <paramref name="Backdrop"/>: the bars «Ajustar» leaves are filled with the
/// same picture or video, enlarged and blurred, as on the projector.
/// <paramref name="Zoom"/>, <paramref name="OffsetX"/>, <paramref name="OffsetY"/>,
/// <paramref name="FrameWidth"/> and <paramref name="FrameHeight"/> are the framing of
/// its «Propiedades» (the shifts in screens, the fixed size over 1920×1080; 0 when
/// it has none), so the stream frames it as the projector does.
/// </summary>
public sealed record RemoteOutputMedia(
    int Id, string Kind, string Fit, bool Loop, bool Backdrop = false,
    double Zoom = 1, double OffsetX = 0, double OffsetY = 0, int FrameWidth = 0, int FrameHeight = 0);
