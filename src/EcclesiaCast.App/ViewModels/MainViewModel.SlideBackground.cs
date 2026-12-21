using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using Serilog;

namespace EcclesiaCast.App.ViewModels;

/// <summary>
/// A background of its own for each slide of a song (asked for on 20/12/2026,
/// as in Holyrics): one for the verses and another for the chorus, say. It
/// goes on by itself as the slide goes live, and the next slide without one
/// gives back the song's background (or the one that was on).
/// </summary>
public sealed partial class MainViewModel
{
    private readonly SlideBackgroundRun _slideBackgrounds = new();

    /// <summary>The media a slide's own background points at, if it is still in the library.</summary>
    private MediaItem? SlideOwnBackground(SlideOverride? over) =>
        over?.BackgroundMediaId is int id ? _allMedia.FirstOrDefault(m => m.Id == id) : null;

    /// <summary>The own background of a card of the grid, if it has one.</summary>
    public MediaItem? SlideBackgroundOf(SlideItemViewModel? item) =>
        item is { SectionId: not 0 } ? SlideOwnBackground(item.Slide.Override) : null;

    /// <summary>True when other slides of the song have the same name as this one («Coro» and «Coro»).</summary>
    public bool HasSlidesOfSameKind(SlideItemViewModel? item) =>
        SectionOf(item) is { } section && SelectedSong is { } song
        && song.Sections.Any(s => s.Id != section.Id && SameKind(s, section));

    private static bool SameKind(SongSection a, SongSection b) =>
        string.Equals(a.Label.Trim(), b.Label.Trim(), StringComparison.CurrentCultureIgnoreCase);

    /// <summary>«Fondo de esta diapositiva → Elegir…»: the media becomes the slide's own background.</summary>
    public void SetSlideBackground(SlideItemViewModel? item, MediaItem? media)
    {
        if (SectionOf(item) is not { } section || media is null)
            return;
        if (!FitsAsSlideBackground(media))
            return;

        SaveSlideBackgrounds([section], media, $"«{section.Label}» va a poner el fondo «{media.Name}» cada vez que la proyectes.");
    }

    /// <summary>«Fondo de esta diapositiva → Usar el fondo que está en pantalla».</summary>
    [RelayCommand]
    private void UseCurrentBackgroundForSlide(SlideItemViewModel? item)
    {
        var current = _presentation.Background;
        var media = current is { Id: > 0 } ? _allMedia.FirstOrDefault(m => m.Id == current.Id) : null;
        if (media is null || media.Type is not (MediaType.Image or MediaType.Video or MediaType.YouTube))
        {
            StatusText = "No hay una imagen o un video de fondo en pantalla. Poné uno de Medios y volvé a tocar acá.";
            return;
        }

        SetSlideBackground(item, media);
    }

    [RelayCommand]
    private void RemoveSlideBackground(SlideItemViewModel? item)
    {
        if (SectionOf(item) is not { } section || section.GetOverride()?.BackgroundMediaId is null)
            return;

        SaveSlideBackgrounds([section], null, $"«{section.Label}» ya no tiene un fondo propio: usa el de la canción.");
    }

    /// <summary>«Poner este fondo en todas las «Coro»»: the slide's own background on the others of its name.</summary>
    [RelayCommand]
    private void SlideBackgroundToSameKind(SlideItemViewModel? item)
    {
        if (SectionOf(item) is not { } section || SelectedSong is not { } song)
            return;

        var media = SlideOwnBackground(section.GetOverride());
        var others = song.Sections.Where(s => SameKind(s, section)).ToList();
        var name = section.Label.Trim();
        SaveSlideBackgrounds(others, media, media is null
            ? $"Las diapositivas «{name}» ya no tienen un fondo propio."
            : $"Las {others.Count} diapositivas «{name}» van a poner el fondo «{media.Name}».");
    }

    private bool FitsAsSlideBackground(MediaItem media)
    {
        if (media.Type is not (MediaType.Image or MediaType.Video or MediaType.YouTube))
        {
            StatusText = "Como fondo de una diapositiva sirve una imagen, un video o un YouTube.";
            return false;
        }

        if (Playable(media).Behavior == MediaBehavior.Foreground)
        {
            ExplainWhyNotABackground(media, "la letra");
            return false;
        }

        return true;
    }

    private void SaveSlideBackgrounds(IReadOnlyList<SongSection> sections, MediaItem? media, string done)
    {
        if (SelectedSong is not { } song || sections.Count == 0)
            return;

        var onAir = IsGridOnAir && _liveSlideOrigin == SlideOrigin.Song;
        var before = SongSnapshot.Of(song);
        foreach (var section in sections)
            section.SetOverride(SlideOverride.WithBackground(section.GetOverride(), media?.Id));

        RememberSongChange(before, media is null ? "quitar el fondo de la diapositiva" : "el fondo de la diapositiva");
        NoteAction(media is null
            ? $"Quitar el fondo propio de {sections.Count} diapositiva(s) de «{song.Title}»"
            : $"Fondo propio de {sections.Count} diapositiva(s) de «{song.Title}»: {media.Name}");
        var saved = _songs.Save(song);
        ReloadSongKeepingPlace(saved.Id);
        StatusText = done;

        // The live slide is one of them: its background changes now too.
        if (onAir && LiveSlideIndex >= 0 && LiveSlideIndex < Slides.Count)
            ApplySlideOwnBackground(SlideBackgroundOf(Slides[LiveSlideIndex]));
    }

    /// <summary>
    /// Called as a slide of a song goes live, after the song's own
    /// background: puts the slide's, or gives back the one it covered.
    /// </summary>
    private void ApplySlideOwnBackground(MediaItem? own)
    {
        var song = SelectedSong;
        RunSlideBackgroundStep(_slideBackgrounds.Enter(own, _presentation.Background, OwnBackgroundOf(song), FillOf(song) is not null));
    }

    /// <summary>Something that is not this song's slide goes live: a slide's own background gives back the one it covered.</summary>
    private void LeaveSlideBackground() => RunSlideBackgroundStep(_slideBackgrounds.Leave(_presentation.Background));

    private void RunSlideBackgroundStep(SlideBackgroundStep step)
    {
        if (!step.Change)
            return;

        if (step.Media is { } media)
        {
            Log.Information("Fondo propio de la diapositiva: {Media}", media.Name);
            ApplyBackground(media);
        }
        else
        {
            TakeMediaOffForOwnFill();
        }
    }
}
