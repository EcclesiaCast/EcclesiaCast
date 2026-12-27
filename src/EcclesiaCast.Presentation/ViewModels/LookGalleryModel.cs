using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>What the button and the note at the bottom of the gallery say for the card chosen.</summary>
public sealed record LookGalleryApply(string Text, bool CanUse, string Note);

/// <summary>
/// The gallery of looks of a song or a sermon (WPF's <c>LookGalleryWindow</c>,
/// brought to the Mac in tanda 28n): every card is the song or the sermon
/// itself drawn with that look; passing over a card shows it big, a click
/// chooses it and «Usar» puts it. Under the big preview, a few slides of
/// different kinds; a click on one shows it big and on every card. «Sin
/// fondo» takes the background off every card, and a design of the church's
/// own is renamed or deleted here. The WPF window keeps this in its
/// code-behind; this is the same, for the Mac (<c>LookGalleryParityTests</c>
/// reads WPF's file).
/// </summary>
public sealed class LookGalleryModel
{
    private readonly LookGalleryRequest _request;

    /// <summary>The cards as offered, less the designs of its own renamed or deleted here.</summary>
    private readonly List<LookChoice> _choices;

    private bool _withoutBackground;

    public LookGalleryModel(LookGalleryRequest request)
    {
        _request = request;
        _choices = request.Choices.ToList();
        Cards = [.. _choices];
        Focus = Math.Clamp(request.Focus, 0, Math.Max(0, request.Slides.Count - 1));
    }

    public LookGalleryRequest Request => _request;

    /// <summary>The cards shown, in order (with «Sin fondo», without their background).</summary>
    public List<LookChoice> Cards { get; private set; }

    /// <summary>The slide shown big and on the cards (an index into the request's slides).</summary>
    public int Focus { get; set; }

    public string Title => _request.Title;

    public string CardsTitle => _request.IsSermon ? Textos.Galeria_Disenos : Textos.Galeria_TemasYPlantillas;

    public string CardsHint => Textos.Galeria_PasaElMouse;

    public string SamplesHint => _request.IsSermon ? Textos.Galeria_OtrasSermon : Textos.Galeria_OtrasCancion;

    /// <summary>The slides under the big preview show only when there is more than one.</summary>
    public bool ShowsSamples => _request.Slides.Count > 1;

    public string RetouchText => _request.IsSermon ? Textos.Galeria_RetocarDiseno : Textos.Galeria_RetocarLetra;

    public string RetouchHelp => _request.IsSermon ? Textos.Galeria_RetocarDisenoAyuda : Textos.Galeria_RetocarLetraAyuda;

    /// <summary>A slide under the big preview: its label, «(ejemplo)» when it is one.</summary>
    public static string SampleLabel(GallerySlide slide) =>
        slide.IsExample ? string.Format(Textos.Galeria_Ejemplo, slide.Label) : slide.Label;

    /// <summary>The look saved, when another one is on: the way back.</summary>
    public static string NoteOf(LookChoice choice) => choice.IsSaved && !choice.IsOn ? Textos.Galeria_ComoEstaba : string.Empty;

    /// <summary>The headings of the cards, in the order they first come, each with its cards (indexes into <see cref="Cards"/>).</summary>
    public IReadOnlyList<(string Group, IReadOnlyList<int> Cards)> Groups() =>
        Cards.Select((c, i) => (c.Group, i))
            .GroupBy(x => x.Group)
            .Select(g => (g.Key, (IReadOnlyList<int>)g.Select(x => x.i).ToList()))
            .ToList();

    /// <summary>A card drawn with the slide in focus; null when there are no slides.</summary>
    public SlideContent? Preview(LookChoice choice) =>
        _request.Slides.Count == 0 ? null : _request.Slides[Focus].For(choice);

    /// <summary>The card the window opens on: the one on now, or else the first.</summary>
    public LookChoice? FirstChosen => Cards.FirstOrDefault(c => c.IsOn) ?? Cards.FirstOrDefault();

    /// <summary>The card was changed here («Sin fondo»): it is not what is on, even if it is that card.</summary>
    public bool ChangedHere(LookChoice choice) => !_choices.Contains(choice);

    /// <summary>«Usar» does something: the card is not the one on, or it was changed here.</summary>
    public bool CanUse(LookChoice choice) => !choice.IsOn || ChangedHere(choice);

    /// <summary>The button and the note at the bottom, for the card chosen.</summary>
    public LookGalleryApply Apply(LookChoice choice)
    {
        var putNow = !CanUse(choice);
        return new LookGalleryApply(
            putNow ? Textos.Galeria_YaEstaPuesto : string.Format(Textos.Galeria_Usar, FactoryNames.Look(choice)),
            !putNow,
            putNow ? Textos.Galeria_EsElQueTiene
            : _request.InEditor ? Textos.Galeria_SeVeEnElEditor
            : WhatHappens(choice));
    }

    private static string WhatHappens(LookChoice choice) => choice.Kind switch
    {
        LookKind.MainTheme => Textos.Galeria_Pasa_TemaPrincipal,
        LookKind.SharedTheme => Textos.Galeria_Pasa_Tema,
        LookKind.Preset => Textos.Galeria_Pasa_Plantilla,
        LookKind.Design or LookKind.OwnDesign => Textos.Galeria_Pasa_Diseno,
        _ => Textos.Galeria_Pasa_ComoEstaba,
    };

    /// <summary>The buttons of a design of its own show for it when it is chosen (not only looked at) and there is a store.</summary>
    public static bool ShowsOwnButtons(LookChoice choice, bool hovering) =>
        !hovering && choice.Kind == LookKind.OwnDesign && OwnSermonDesignSettings.Current is not null;

    // ── «Sin fondo» ──────────────────────────────────────────────

    public bool WithoutBackground => _withoutBackground;

    /// <summary>«Sin fondo»: every card without its background (or with it again).</summary>
    public void SetWithoutBackground(bool on)
    {
        _withoutBackground = on;
        Cards = [.. LookChoices.WithoutBackground(_choices, on)];
    }

    // ── Diseños propios (tanda M) ────────────────────────────────

    /// <summary>
    /// Renames a design of its own in the store. The card renamed (its place
    /// in <see cref="Cards"/> is kept), or null when the name was taken or
    /// there was nothing to do.
    /// </summary>
    public LookChoice? Rename(LookChoice choice, string? name, out bool taken)
    {
        taken = false;
        if (choice.Kind != LookKind.OwnDesign || OwnSermonDesignSettings.Current is not { } store
            || string.IsNullOrWhiteSpace(name) || name == choice.Name)
            return null;
        if (!store.Rename(choice.Name, name))
        {
            taken = true;
            return null;
        }

        var at = Cards.IndexOf(choice);
        var now = Renamed(choice, name.Trim());
        var original = _choices.FindIndex(c => c.SameAs(choice));
        if (original >= 0)
        {
            // The card comes from the list again, so it is still «the same» as the one offered.
            _choices[original] = Renamed(_choices[original], now.Name);
            now = LookChoices.WithoutBackground([_choices[original]], _withoutBackground)[0];
        }

        if (at >= 0)
            Cards[at] = now;
        return now;
    }

    /// <summary>Takes a design of its own out of the store and of the gallery. False when it could not.</summary>
    public bool Delete(LookChoice choice)
    {
        if (choice.Kind != LookKind.OwnDesign || OwnSermonDesignSettings.Current is not { } store
            || !store.Delete(choice.Name))
            return false;

        var original = _choices.FindIndex(c => c.SameAs(choice));
        if (original >= 0)
            _choices.RemoveAt(original);
        Cards.Remove(choice);
        return true;
    }

    /// <summary>The question before deleting a design of its own.</summary>
    public static string DeleteQuestion(LookChoice choice) => string.Format(Textos.Galeria_BorrarPregunta, choice.Name);

    /// <summary>A card of a design of its own with its new name (the look it puts, too, unless it is the one saved).</summary>
    private static LookChoice Renamed(LookChoice choice, string name)
    {
        var design = choice.Design! with { Name = name };
        return choice with
        {
            Name = name,
            Design = design,
            Theme = choice.IsSaved ? choice.Theme : design.ApplyTo(choice.Theme),
        };
    }
}
