using EcclesiaCast.Core.Localization;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Songs;

/// <summary>What a card of the gallery of looks puts on a song or a sermon.</summary>
public enum LookKind
{
    /// <summary>
    /// The look as it is saved, when no other card is it: a song's own theme,
    /// a sermon whose theme was touched up by hand or that never had a design.
    /// </summary>
    AsItIs,

    /// <summary>The main song theme: the song follows it (it has no theme of its own).</summary>
    MainTheme,

    /// <summary>One of the shared song themes: the song uses it and follows its changes.</summary>
    SharedTheme,

    /// <summary>One of the sermon designs: the theme and the colours of its titles.</summary>
    Design,

    /// <summary>One of the ready-made looks of the theme editor: it becomes the song's own theme.</summary>
    Preset,

    /// <summary>A sermon design the church saved itself (tanda M): put like <see cref="Design"/>.</summary>
    OwnDesign,
}

/// <summary>
/// One card of the gallery of looks: its name, what it does, and the theme the
/// song or the sermon is drawn with if it is chosen.
/// </summary>
public sealed record LookChoice(
    LookKind Kind,
    string Name,
    string Description,
    SlideTheme Theme,
    SermonDesign? Design = null,
    int? ThemeId = null)
{
    /// <summary>The look the song or the sermon has saved.</summary>
    public bool IsSaved { get; init; }

    /// <summary>
    /// The look the editor shows now: the saved one, or the one chosen a
    /// moment ago that is waiting for «Guardar».
    /// </summary>
    public bool IsOn { get; init; }

    /// <summary>
    /// The card's look was changed in the gallery («Sin fondo»): it is saved
    /// as a theme of the song's (or the sermon's) own, whatever the card was.
    /// </summary>
    public bool Retouched { get; init; }

    /// <summary>The heading the card goes under.</summary>
    public string Group => Kind switch
    {
        LookKind.Design => Say.T("Diseños para sermones"),
        LookKind.OwnDesign => Say.T("Tus diseños"),
        LookKind.Preset => Say.T("Plantillas listas"),
        _ => Say.T("Tus temas"),
    };

    /// <summary>The same card, whatever was marked on it.</summary>
    public bool SameAs(LookChoice? other) =>
        other is not null && other.Kind == Kind && other.ThemeId == ThemeId
        && string.Equals(other.Name, Name, StringComparison.Ordinal);

    /// <summary>
    /// A slide's own design as this look leaves it. A sermon design recolours
    /// and places its titles and references; going back to the sermon as it
    /// was takes their colours and places from <paramref name="original"/>
    /// (the slide as it was saved). Songs keep their slides as they are: only
    /// the theme changes.
    /// </summary>
    public SlideOverride? Dress(SlideOverride? now, SlideOverride? original, string? label) => Kind switch
    {
        LookKind.Design or LookKind.OwnDesign when Design is not null => SermonSlides.Restyle(now, label, Design),
        LookKind.AsItIs => SermonSlides.TakeLookFrom(now, original),
        _ => now,
    };
}

/// <summary>The cards of the gallery of looks, for a sermon and for a song.</summary>
public static class LookChoices
{
    /// <summary>
    /// A sermon's cards: the ten designs, and before them the sermon as it is
    /// when it wears none of them (touched up by hand, or never given one).
    /// <paramref name="saved"/> is the theme it has saved; <paramref name="pending"/>
    /// the design chosen in the editor and not saved yet.
    /// </summary>
    public static IReadOnlyList<LookChoice> ForSermon(
        SlideTheme saved, bool followsMain, SermonDesign? pending = null, IReadOnlyList<SermonDesign>? own = null,
        bool hasQr = false)
    {
        own ??= [];
        var wearing = SermonDesign.Of(saved);
        var wearingOwn = wearing is null || SermonDesigns.Known.Contains(wearing) ? null : OwnSermonDesigns.Find(own, wearing);
        var list = new List<LookChoice>();
        if (wearing is null)
        {
            list.Add(new LookChoice(LookKind.AsItIs,
                followsMain ? Say.T("Tema principal") : Say.T("Como está ahora"),
                followsMain
                    ? Say.T("Todavía no tiene diseño: usa el tema principal de las canciones")
                    : Say.T("Su tema, retocado a mano"),
                saved) { IsSaved = true });
        }
        else if (!SermonDesigns.Known.Contains(wearing) && wearingOwn is null)
        {
            // A design retouched in the sermon design editor: its own card, first.
            list.Add(new LookChoice(LookKind.AsItIs, wearing.Name,
                Say.T("Tu diseño, retocado en el editor de diseño del sermón"), saved, wearing) { IsSaved = true });
        }

        // The designs of the church's own (tanda M), before the program's.
        foreach (var design in own)
        {
            var isSaved = design == wearingOwn;
            list.Add(new LookChoice(LookKind.OwnDesign, design.Name,
                Say.T("Tu diseño, guardado desde el editor del diseño del sermón"),
                isSaved ? saved : design.ApplyTo(saved), design) { IsSaved = isSaved });
        }

        // The designs for announcements go first on a sermon with a QR code.
        var program = hasQr || (wearing is not null && SermonDesigns.ForQr.Contains(wearing))
            ? SermonDesigns.ForQr.Concat(SermonDesigns.All)
            : SermonDesigns.All;
        foreach (var design in program)
        {
            var isSaved = design == wearing;
            list.Add(new LookChoice(LookKind.Design, design.Name, design.Description,
                isSaved ? saved : design.ApplyTo(saved), design) { IsSaved = isSaved });
        }

        return MarkOn(list, pending is null
            ? null
            : c => c.Kind is LookKind.Design or LookKind.OwnDesign && c.Design is { } d
                   && (d == pending || d.Name == pending.Name));
    }

    /// <summary>
    /// A song's cards: its own theme (when it has one), the main theme, the
    /// other shared song themes and the ready-made looks. <paramref name="saved"/>
    /// is the theme the song is drawn with today; <paramref name="pending"/>
    /// the card chosen in the editor and not saved yet.
    /// </summary>
    public static IReadOnlyList<LookChoice> ForSong(
        SongThemeState state, SlideTheme saved, SlideTheme main, IEnumerable<SlideTheme> shared,
        LookChoice? pending = null)
    {
        var list = new List<LookChoice>();
        if (state == SongThemeState.Own)
        {
            list.Add(new LookChoice(LookKind.AsItIs, Say.T("Su tema propio"),
                Say.T("Como la dejaste: es sólo de esta canción y cambiar el tema principal no la toca"),
                saved, ThemeId: saved.Id) { IsSaved = true });
        }

        list.Add(new LookChoice(LookKind.MainTheme, Say.T("Tema principal"),
            Say.F("«{0}»: la canción lo sigue, y si cambiás el tema principal cambia también acá", main.Name),
            main) { IsSaved = state == SongThemeState.FollowsMain });

        foreach (var theme in shared)
        {
            var chosen = state == SongThemeState.Chosen && theme.Id == saved.Id;
            if (theme.Id == main.Id || theme.OwnerSongId is not null || (theme.Kind != ThemeKind.Song && !chosen))
                continue;
            list.Add(new LookChoice(LookKind.SharedTheme, theme.Name,
                Say.T("Uno de tus temas: la canción lo usa y sigue sus cambios"), theme, ThemeId: theme.Id)
            {
                IsSaved = chosen,
            });
        }

        foreach (var preset in ThemePresets.All)
        {
            var look = preset.ApplyTo(saved);
            look.Kind = ThemeKind.Song;
            list.Add(new LookChoice(LookKind.Preset, preset.Name,
                Say.T(preset.Description) + Say.T(". Queda como tema propio de la canción"), look));
        }

        return MarkOn(list, pending is null ? null : pending.SameAs);
    }

    /// <summary>
    /// The cards with «Sin fondo» ticked (asked for on 10/12/2026): every look
    /// without its background, to go over the camera or a video. A card
    /// already without one stays as it is; the rest lose theirs, and a design
    /// remembers it. A card that changes is no longer the one saved, so it
    /// can be used; the main theme or a shared one becomes then a theme of
    /// the song's own (<see cref="LookChoice.Retouched"/>), since the theme
    /// itself is not changed.
    /// </summary>
    public static IReadOnlyList<LookChoice> WithoutBackground(IReadOnlyList<LookChoice> cards, bool on)
    {
        if (!on)
            return cards;

        return cards.Select(card =>
        {
            if (card.Theme.TransparentBackground)
                return card;

            var retouched = card.Kind is not (LookKind.Preset or LookKind.Design or LookKind.OwnDesign);
            if (card.Design is { } design)
            {
                var clear = design with { Transparent = true };
                return card with { Design = clear, Theme = clear.ApplyTo(card.Theme), IsSaved = false, Retouched = retouched };
            }

            var theme = card.Theme.Clone();
            theme.TransparentBackground = true;
            return card with { Theme = theme, IsSaved = false, Retouched = retouched };
        }).ToList();
    }

    /// <summary>
    /// Marks the card the editor shows now: the one chosen and waiting, or
    /// else the saved one. A pending choice that is no longer offered falls
    /// back to the saved one.
    /// </summary>
    private static IReadOnlyList<LookChoice> MarkOn(List<LookChoice> list, Func<LookChoice, bool>? isPending)
    {
        var on = isPending is null ? -1 : list.FindIndex(c => isPending(c));
        if (on < 0)
            on = list.FindIndex(c => c.IsSaved);
        return list.Select((c, i) => c with { IsOn = i == on }).ToList();
    }
}
