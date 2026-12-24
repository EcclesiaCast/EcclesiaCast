using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// A slide of the song or the sermon shown in the gallery of looks. Each card
/// draws it with its own look (<see cref="For"/>).
/// </summary>
/// <param name="Label">What the slide is («Título», «Coro»…), as the editor names it.</param>
/// <param name="Content">The slide as it is drawn now.</param>
/// <param name="Original">Its own design as it was saved, to go back to it.</param>
/// <param name="KeepsTheme">A verse in the Bible's look: it keeps the Bible theme whatever the look.</param>
/// <param name="IsExample">Words of example, for a kind of slide the sermon does not have yet.</param>
public sealed record GallerySlide(
    string Label, SlideContent Content, SlideOverride? Original, bool KeepsTheme = false, bool IsExample = false)
{
    /// <summary>The slide as it is drawn with <paramref name="choice"/>.</summary>
    public SlideContent For(LookChoice choice) =>
        KeepsTheme
            ? Content
            : Content with { Theme = choice.Theme, Override = choice.Dress(Content.Override, Original, Label) };
}

/// <summary>What the gallery of looks shows: the cards and the slides to judge them on.</summary>
public sealed class LookGalleryRequest
{
    /// <summary>The window's title: «Diseño del sermón «…»» or «Tema de la canción «…»».</summary>
    public required string Title { get; init; }

    /// <summary>True for a sermon: its cards are designs.</summary>
    public bool IsSermon { get; init; }

    public required IReadOnlyList<LookChoice> Choices { get; init; }

    public required IReadOnlyList<GallerySlide> Slides { get; init; }

    /// <summary>The shape the cards and the big preview are drawn in (tanda U).</summary>
    public required Core.Presentation.SlideCanvas Canvas { get; init; }

    /// <summary>The slide shown big and on the cards first (an index into <see cref="Slides"/>).</summary>
    public int Focus { get; init; }

    /// <summary>
    /// Opened from the editor: what is chosen waits for its «Guardar».
    /// Otherwise it is saved as soon as it is applied.
    /// </summary>
    public bool InEditor { get; init; }

    /// <summary>
    /// The song's (or the sermon's) own background, as a picture (a frame of
    /// it, if it is a video): on the screen it goes behind the words whatever
    /// the look, so the gallery shows it too. Null: it has none. It is the
    /// picture the screen knows how to draw (see <see cref="IImageFactory"/>).
    /// </summary>
    public object? Backdrop { get; init; }
}

/// <summary>The card chosen in the gallery, and whether the theme editor opens on it afterwards.</summary>
public sealed record LookGalleryAnswer(LookChoice Choice, bool Retouch);

/// <summary>What the editor and the main window share when they fill the gallery.</summary>
public static class GallerySlides
{
    /// <summary>Slides of example for the kinds (title, points, verse) a sermon does not have, up to four in all.</summary>
    public static void AddSermonExamples(
        List<GallerySlide> slides, IReadOnlyList<string?> labels, Core.Themes.SlideTheme theme, string title)
    {
        foreach (var format in LookSamples.MissingKinds(labels))
        {
            if (slides.Count >= LookSamples.Max)
                break;
            var example = LookSamples.Example(format, theme.TextColor, title);
            var over = example.GetOverride();
            slides.Add(new GallerySlide(example.Label, new SlideContent(example.Text, Theme: theme, Override: over),
                over, IsExample: true));
        }
    }
}

/// <summary>What the sermon design editor starts from (tanda I, 10/12/2026).</summary>
public sealed class SermonDesignRequest
{
    /// <summary>The window's title: «Diseño del sermón «…»».</summary>
    public required string Title { get; init; }

    /// <summary>The sermon, which keeps the shape its editors draw in (tanda U).</summary>
    public required Core.Songs.Song Song { get; init; }

    /// <summary>The design to retouch.</summary>
    public required SermonDesign Design { get; init; }

    /// <summary>The sermon's theme, which the design is put on (its transitions and the rest stay).</summary>
    public required Core.Themes.SlideTheme Theme { get; init; }

    /// <summary>
    /// A title, a slide of points and a verse of the sermon (one of example
    /// where it has none), in <see cref="LookSamples.DesignKinds"/>'s order.
    /// </summary>
    public required IReadOnlyList<GallerySlide> Slides { get; init; }

    /// <summary>The sermon's own background, as in <see cref="LookGalleryRequest.Backdrop"/>.</summary>
    public object? Backdrop { get; init; }

    /// <summary>The designs of the church's own (tanda M): their names, to offer replacing one.</summary>
    public IReadOnlyList<string> OwnNames { get; init; } = [];

    /// <summary>The design retouched is one of the church's own: «Guardar como diseño nuevo» starts on its name.</summary>
    public bool IsOwn { get; init; }
}

/// <summary>
/// What the sermon design editor left (tanda M): the design, and whether it
/// was saved as a design of its own for every sermon (with its name, and
/// whether it replaces one of the same name) or only for this sermon.
/// </summary>
public sealed record SermonDesignAnswer(SermonDesign Design, string? NewName = null, bool Replace = false)
{
    public bool SaveAsNew => NewName is not null;
}

public static partial class GallerySlidesForDesign
{
    /// <summary>
    /// The three slides the sermon design editor shows: the sermon's first
    /// title, points and verse, or a slide of example for a kind it lacks.
    /// <paramref name="slideAt"/> gives a slide of the sermon as it is drawn now.
    /// </summary>
    public static IReadOnlyList<GallerySlide> Pick(
        IReadOnlyList<string?> labels, Func<int, SlideContent> slideAt, Core.Themes.SlideTheme theme, string title)
    {
        var picked = LookSamples.ForDesign(labels, i => slideAt(i).Override?.Verses is { Look: VerseLook.Bible });
        return picked.Select((index, n) =>
        {
            if (index >= 0)
            {
                var content = slideAt(index);
                return new GallerySlide(labels[index] ?? string.Empty, content, content.Override);
            }

            var example = LookSamples.Example(LookSamples.DesignKinds[n], theme.TextColor, title);
            var over = example.GetOverride();
            return new GallerySlide(example.Label, new SlideContent(example.Text, Theme: theme, Override: over),
                over, IsExample: true);
        }).ToList();
    }
}
