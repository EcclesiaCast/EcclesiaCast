using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Core.Media;

namespace EcclesiaCast.App.ViewModels;

public sealed partial class MainViewModel
{
    // ── Ver antes de proyectar ───────────────────────────────────
    // An option, off by default: a click on a slide (a verse, a part of a
    // song, a page) only shows it on the PREVIEW, and it takes a double click
    // or Enter to put it on the screen. The arrows go on projecting, and so
    // does whatever already asked for more than a click (the double clicks of
    // the lists, Enter in the search boxes) or comes from the phone.

    private const string PreviewBeforeProjectKey = "projection.preview-first";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VerseButtonHint))]
    private bool _previewBeforeProject;

    public string VerseButtonHint => PreviewBeforeProject
        ? "Clic: verlo en PREVIEW · Doble clic o Enter: proyectarlo"
        : "Proyecta este versículo";

    private void LoadPreviewBeforeProject()
    {
        _previewBeforeProject = _settings.Get(PreviewBeforeProjectKey) == "1";

        // Each card words its tooltip after the option.
        Slides.CollectionChanged += (_, args) =>
        {
            foreach (var slide in args.NewItems?.OfType<SlideItemViewModel>() ?? [])
                slide.PreviewFirst = PreviewBeforeProject;
        };
    }

    partial void OnPreviewBeforeProjectChanged(bool value)
    {
        _settings.Set(PreviewBeforeProjectKey, value ? "1" : "0");
        foreach (var slide in Slides)
            slide.PreviewFirst = value;

        StatusText = value
            ? "Ver antes de proyectar: prendido. Un clic muestra la diapositiva en PREVIEW; doble clic o Enter la proyecta."
            : "Ver antes de proyectar: apagado. Un clic proyecta la diapositiva.";
    }

    /// <summary>Marks a card and shows it on the PREVIEW, leaving the screen as it is.</summary>
    private void ShowBeforeProjecting(int index)
    {
        if (index < 0 || index >= Slides.Count)
            return;

        SetPreviewIndex(index);
        StatusText = $"En PREVIEW, sin proyectar: {Slides[index].Label}. Doble clic o Enter la proyecta.";
    }

    /// <summary>
    /// The double click, or Enter, on a card that is already on the PREVIEW:
    /// it goes on the screen. False when there is nothing to confirm (the
    /// option is off, or the card is not the marked one): the click then does
    /// what a single click does. That is what keeps a double click on «Siguiente»,
    /// which fills the grid with another chapter on its first click, from
    /// projecting whatever card ends up under the mouse.
    /// </summary>
    public bool ConfirmSlide(SlideItemViewModel slide)
    {
        if (!PreviewBeforeProject || !slide.IsPreviewed || slide.JumpTarget is not null || !Slides.Contains(slide))
            return false;

        GoLiveSlide(slide.Index);
        return true;
    }

    /// <summary>Enter with nothing in particular picked: projects the card on the PREVIEW, if there is one.</summary>
    public bool ConfirmPreviewedSlide() =>
        PreviewSlideIndex >= 0 && PreviewSlideIndex < Slides.Count && ConfirmSlide(Slides[PreviewSlideIndex]);

    /// <summary><see cref="ConfirmSlide"/> from the verse buttons of the Bible.</summary>
    public bool ConfirmVerse(VerseOption verse)
    {
        if (_currentPassage is null)
            return false;

        var index = FindVerseSlide(_currentPassage.Chapter, verse.Number);
        return index >= 0 && ConfirmSlide(Slides[index]);
    }

    /// <summary>True while a click on a card of the media bar is being handled.</summary>
    private bool _mediaCardClicked;

    /// <summary>
    /// A plain click on a card of the media bar. On a page of a presentation it
    /// is a click on a slide, so it waits like one with the option on; a
    /// background or an announcement goes on the screen as always.
    /// </summary>
    public void ClickMediaCard(MediaItem media)
    {
        _mediaCardClicked = true;
        try
        {
            ApplyBackgroundCommand.Execute(media);
        }
        finally
        {
            _mediaCardClicked = false;
        }
    }
}
