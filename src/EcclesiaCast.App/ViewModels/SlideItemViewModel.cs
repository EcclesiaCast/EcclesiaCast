using System.IO;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.App.ViewModels;

/// <summary>One card in the slide grid.</summary>
public sealed partial class SlideItemViewModel(
    int index, string label, SlideContent slide,
    BibleReference? jumpTarget = null, bool jumpToEnd = false, int sectionId = 0)
    : ObservableObject
{
    public int Index { get; } = index;
    public string Label { get; } = label;
    public SlideContent Slide { get; } = slide;

    /// <summary>Song section behind this slide (0 for Bible/quick-text slides).</summary>
    public int SectionId { get; } = sectionId;

    /// <summary>
    /// The title slide or the empty end slide of a song (Settings → Canciones):
    /// projected as the song, but with no section behind it, so it cannot be
    /// edited, copied, moved or deleted.
    /// </summary>
    public bool IsSongExtra { get; init; }

    /// <summary>A slide of the open song: one of its sections or its title or end slide.</summary>
    public bool IsSongSlide => SectionId != 0 || IsSongExtra;

    /// <summary>
    /// Verses behind a Bible slide; null for everything else. Several slides
    /// share it when a long verse is split over them.
    /// </summary>
    public VerseGroup? Verses { get; init; }

    /// <summary>
    /// When set, activating this card doesn't project it: it loads this
    /// passage instead (the previous/next chapter cards).
    /// </summary>
    public BibleReference? JumpTarget { get; } = jumpTarget;

    /// <summary>
    /// True on the "previous chapter" card: after the jump, go live on the
    /// last verse instead of the first, so backward reading is continuous.
    /// </summary>
    public bool JumpToEnd { get; } = jumpToEnd;

    public string PreviewText => CardText ?? Slide.MainText;

    /// <summary>What the card says when it is more than the main text: a sermon's slide with its boxes.</summary>
    public string? CardText { get; init; }

    /// <summary>
    /// The picture of the slide's own background (asked for on 20/12/2026):
    /// the card shows it behind the words instead of the song's. Null on a
    /// slide without one.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOwnBackdrop))]
    private System.Windows.Media.ImageSource? _ownBackdrop;

    /// <summary>The slide has a background of its own (its picture may still be on its way).</summary>
    public bool HasOwnBackdrop => OwnBackdrop is not null;

    /// <summary>
    /// The media behind a card of a presentation (a page of a PDF, a picture,
    /// a video); null on every other card. The <see cref="Slide"/> of such a
    /// card only says «Página 3» for the stage and the phone: it never goes
    /// on screen as text. Settable because a reload of the library hands out
    /// new objects for the same pages: the card follows them, so what it
    /// projects or edits is never an old copy.
    /// </summary>
    public MediaItem? Page { get; set; }

    public bool IsPage => Page is not null;

    /// <summary>
    /// The previous/next chapter card: it only says where it goes, in plain
    /// text. Every other card that projects words is drawn as the screen
    /// shows it (<see cref="Controls.SlideThumbnail"/>); a page shows its picture.
    /// </summary>
    public bool IsJump => JumpTarget is not null;

    private System.Windows.Media.ImageSource? _pageImage;
    private bool _pageImageLoaded;

    /// <summary>
    /// The picture of the card: the page's small poster, never the 4K file.
    /// Without a poster the picture itself is read at the width of a card.
    /// Read the first time the card is drawn.
    /// </summary>
    public System.Windows.Media.ImageSource? PageImage
    {
        get
        {
            if (!_pageImageLoaded)
            {
                _pageImageLoaded = true;
                _pageImage = Page is null ? null : LoadPageImage(Page);
            }

            return _pageImage;
        }
    }

    private static System.Windows.Media.ImageSource? LoadPageImage(MediaItem page)
    {
        var poster = !string.IsNullOrWhiteSpace(page.ThumbnailPath) && File.Exists(page.ThumbnailPath);
        var path = poster ? page.ThumbnailPath : page.Type == MediaType.Image ? page.Path : null;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return null;

        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(path);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            if (!poster)
                bitmap.DecodePixelWidth = 220;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Tooltip of the grid card. Only song cards can be dragged to another
    /// place; Bible cards get the text that matches what their click and
    /// right click really do.
    /// </summary>
    public string CardToolTip
    {
        get
        {
            const string Wait = "Clic: verla en PREVIEW · Doble clic o Enter: proyectar";
            if (IsSongExtra)
                return (PreviewFirst ? Wait : "Clic: proyectar")
                    + " · La agrega el programa a cada canción (Ajustes → Canciones): no se edita ni se mueve";

            if (PreviewFirst && JumpTarget == null)
            {
                if (Page != null)
                    return Wait + " · Clic derecho: Propiedades";
                if (Verses != null)
                    return Wait + " · Clic derecho: agregar a la playlist";
                if (SectionId != 0)
                    return Wait + " · Arrastrar (con el orden destrabado 🔓): cambiarla de lugar · Clic derecho: más opciones";
                return Wait;
            }

            if (Page != null)
                return "Clic: proyectar esta página · Clic derecho: Propiedades";
            if (JumpTarget != null)
                return JumpToEnd
                    ? "Clic: abre el capítulo anterior sin proyectar"
                    : "Clic: abre el capítulo siguiente sin proyectar";
            if (Verses != null)
                return "Clic: proyectar · Clic derecho: agregar a la playlist";
            if (SectionId != 0)
                return "Clic: proyectar · Arrastrar (con el orden destrabado 🔓): cambiarla de lugar · Clic derecho: más opciones";
            return "Clic: proyectar";
        }
    }

    /// <summary>«Ver antes de proyectar» is on: a click only previews, and the tooltip says so.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CardToolTip))]
    private bool _previewFirst;

    /// <summary>The card last projected from this grid; it may no longer be on the air.</summary>
    [ObservableProperty]
    private bool _isLive;

    /// <summary>The card that is on the air right now.</summary>
    [ObservableProperty]
    private bool _isOnAir;

    /// <summary>Selected as "next up" (e.g. the verse a reference points to), not live yet.</summary>
    [ObservableProperty]
    private bool _isPreviewed;

    /// <summary>Has the words typed in «Buscar en la letra».</summary>
    [ObservableProperty]
    private bool _isSearchMatch;

    /// <summary>The match Enter would project («2 de 3»).</summary>
    [ObservableProperty]
    private bool _isSearchCurrent;
}
