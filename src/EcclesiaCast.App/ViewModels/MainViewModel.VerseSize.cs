using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.App.ViewModels;

/// <summary>
/// A− / A+ beside «Dividir»: the letters of the live verse bigger or smaller,
/// without touching the Bible's theme. It lasts while the verses come from the
/// same chapter (<see cref="LiveVerseSize"/>). The bigger slide goes through
/// <see cref="IPresentationService"/>, so the screen, the previews, the stage's
/// copy of the screen and OBS all show it the same.
/// </summary>
public sealed partial class MainViewModel
{
    private readonly LiveVerseSize _verseSize = new();

    /// <summary>The live verse as the theme draws it, to draw it again at another size.</summary>
    private SlideContent? _liveVerseBase;

    /// <summary>«100 %», «120 %»: between the two buttons.</summary>
    [ObservableProperty]
    private string _verseSizeLabel = "100 %";

    /// <summary>The verse is not at the theme's size: the box lights up and its click goes back.</summary>
    [ObservableProperty]
    private bool _isVerseSizeChanged;

    /// <summary>
    /// The verse about to go live, at the size chosen for its chapter. Another
    /// chapter goes back to the theme's size.
    /// </summary>
    private SlideContent SizedVerse(SlideContent slide, int chapter)
    {
        _liveVerseBase = slide;
        if (_currentPassage is { } passage && _verseSize.Enter(passage.BookNumber, chapter))
            ShowVerseSize();
        return _verseSize.Apply(slide);
    }

    [RelayCommand]
    private void BiggerVerse() => ResizeVerse(+1);

    [RelayCommand]
    private void SmallerVerse() => ResizeVerse(-1);

    [RelayCommand]
    private void ResetVerseSize()
    {
        if (!_verseSize.Reset())
            return;

        NoteAction("Versículo al tamaño del tema");
        RedrawLiveVerse();
    }

    private void ResizeVerse(int direction)
    {
        // With no verse up, the size waits for the first verse of the chapter
        // that is open; one of another chapter starts at the theme's size.
        if (!IsVerseLive && _currentPassage is { } open)
            _verseSize.Enter(open.BookNumber, open.Chapter);

        if (!_verseSize.Nudge(direction))
            return;

        NoteAction($"Versículo en vivo al {_verseSize.Label}");
        RedrawLiveVerse();
    }

    private bool IsVerseLive =>
        _liveSlideOrigin == SlideOrigin.Bible && _liveVerseBase is not null && _presentation.CurrentSlide is not null;

    private void RedrawLiveVerse()
    {
        ShowVerseSize();
        if (IsVerseLive)
            _presentation.Redraw(_verseSize.Apply(_liveVerseBase!));

        StatusText = _verseSize.IsChanged
            ? $"Versículo al {_verseSize.Label} del tamaño del tema, hasta que pases a otro capítulo. Si no entra, se achica solo."
            : "Versículo al tamaño del tema.";
    }

    private void ShowVerseSize()
    {
        VerseSizeLabel = _verseSize.Label;
        IsVerseSizeChanged = _verseSize.IsChanged;
    }
}
