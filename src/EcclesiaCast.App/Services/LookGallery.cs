using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.App.Services;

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

    /// <summary>The slide shown big and on the cards first (an index into <see cref="Slides"/>).</summary>
    public int Focus { get; init; }

    /// <summary>
    /// Opened from the editor: what is chosen waits for its «Guardar».
    /// Otherwise it is saved as soon as it is applied.
    /// </summary>
    public bool InEditor { get; init; }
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
