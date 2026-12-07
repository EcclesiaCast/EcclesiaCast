using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;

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
        if (!value)
            ForgetPreviewChosenMedia();

        StatusText = value
            ? "Ver antes de proyectar: prendido. Un clic muestra la diapositiva, la imagen o el video en PREVIEW; doble clic o Enter lo proyecta."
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
        RememberLiveVerse(slide.Index);
        return true;
    }

    /// <summary>Enter with nothing in particular picked: projects the card on the PREVIEW, if there is one.</summary>
    public bool ConfirmPreviewedSlide()
    {
        if (PreviewSlideIndex >= 0 && PreviewSlideIndex < Slides.Count && ConfirmSlide(Slides[PreviewSlideIndex]))
            return true;

        // No card marked, but a picture or a video waits on the PREVIEW: it goes on.
        if (!PreviewBeforeProject || _previewChosenSource is null)
            return false;

        ProjectPreviewChosenMedia();
        return true;
    }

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
        // With the option on, a picture or a video waits on the PREVIEW too.
        if (PreviewBeforeProject && CanWaitOnPreview(media))
        {
            ChooseMediaForPreview(media);
            return;
        }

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

    // ── Un medio en PREVIEW antes de ponerlo (tanda 9) ──
    // With «Ver antes de proyectar» on, a click on a picture or a video of the
    // media bar shows it on the PREVIEW: a background behind the marked slide
    // (to see how a song looks on it), a foreground alone. A double click, or
    // Enter, puts it on; projecting a slide takes the background along.

    /// <summary>The media waiting on the PREVIEW, as it would go on screen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewShownSlide), nameof(HasPreviewChosenMedia), nameof(PreviewChosenMediaText))]
    private MediaItem? _previewChosenMedia;

    /// <summary>What would fill the screen behind <see cref="PreviewChosenMedia"/>.</summary>
    [ObservableProperty]
    private MediaItem? _previewChosenFill;

    /// <summary>The library's card behind <see cref="PreviewChosenMedia"/>: what gets projected.</summary>
    private MediaItem? _previewChosenSource;

    public bool HasPreviewChosenMedia => PreviewChosenMedia is not null;

    public string PreviewChosenMediaText => PreviewChosenMedia is not { } media
        ? string.Empty
        : media.Behavior == MediaBehavior.Foreground
            ? $"Sin poner: «{media.Name}». Doble clic o Enter lo pone."
            : $"Fondo sin poner: «{media.Name}». Doble clic, Enter o proyectar la diapositiva lo pone.";

    /// <summary>The slide the PREVIEW draws: none over a foreground, which goes alone.</summary>
    public SlideContent? PreviewShownSlide =>
        PreviewChosenMedia is { Behavior: MediaBehavior.Foreground } ? null : PreviewSlide;

    /// <summary>
    /// Only a picture or a video of the library: a page of a presentation is a
    /// slide (it already waits as one), and a web page, a window or YouTube are
    /// feeds the PREVIEW cannot play.
    /// </summary>
    private bool CanWaitOnPreview(MediaItem media) =>
        media.Type is MediaType.Image or MediaType.Video && !IsPresentationTab(media.Category);

    private void ChooseMediaForPreview(MediaItem media)
    {
        media = CurrentMedia(media);
        var shown = Resolved(media);

        _previewChosenSource = media;
        PreviewChosenFill = ResolveFill(shown);
        PreviewChosenMedia = shown;

        // The PREVIEW has to be the one on show, and showing what comes next.
        if (IsOutputMerged)
            MergedTab = 1;
        else
            SplitPreviewMode = 0;

        StatusText = shown.Behavior == MediaBehavior.Foreground
            ? $"En PREVIEW, sin poner: «{shown.Name}». Doble clic o Enter lo pone."
            : $"En PREVIEW, sin poner: el fondo «{shown.Name}» con la diapositiva marcada. Doble clic o Enter lo pone; proyectar la diapositiva también.";
    }

    /// <summary>Takes the waiting media off the PREVIEW, leaving the screen as it is.</summary>
    [RelayCommand]
    private void ForgetPreviewChosenMedia()
    {
        _previewChosenSource = null;
        PreviewChosenMedia = null;
        PreviewChosenFill = null;
    }

    /// <summary>
    /// The double click, or Enter, on the card waiting on the PREVIEW: it goes
    /// on screen. False when that card is not the one waiting.
    /// </summary>
    public bool ConfirmMedia(MediaItem media)
    {
        if (!PreviewBeforeProject || _previewChosenSource is not { } source || source.Id != media.Id)
            return false;

        ProjectPreviewChosenMedia();
        return true;
    }

    private void ProjectPreviewChosenMedia()
    {
        if (_previewChosenSource is not { } source)
            return;

        ForgetPreviewChosenMedia();
        ApplyBackgroundCommand.Execute(source);
    }

    /// <summary>
    /// A slide goes on screen while a media waits on the PREVIEW: a background
    /// goes along with it (that is what was being tried); a foreground would
    /// come off at once under the words, so it is dropped.
    /// </summary>
    private void TakePreviewChosenMediaAlong()
    {
        if (PreviewChosenMedia is not { } chosen)
            return;

        if (chosen.Behavior == MediaBehavior.Foreground)
            ForgetPreviewChosenMedia();
        else
            ProjectPreviewChosenMedia();
    }
}
