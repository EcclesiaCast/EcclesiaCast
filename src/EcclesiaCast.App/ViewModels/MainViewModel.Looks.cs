using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.App.ViewModels;

/// <summary>
/// The gallery of looks of a song or a sermon (10/12/2026): a sermon's
/// designs, a song's themes and ready-made looks, each drawn with the song or
/// the sermon itself. From the main window what is chosen is saved at once;
/// from the editor it waits for «Guardar».
/// </summary>
public partial class MainViewModel
{
    /// <summary>The cards for a song or a sermon, with the one waiting in the editor (if any) marked as on.</summary>
    private IReadOnlyList<LookChoice> LookChoicesFor(Song song, LookChoice? pending)
    {
        var saved = ResolveSongTheme(song);
        var state = new SongThemes(_themes, _songs).StateOf(song);
        return song.IsSermon
            ? LookChoices.ForSermon(saved, state == SongThemeState.FollowsMain, pending?.Design)
            : LookChoices.ForSong(state, saved, DefaultSongTheme, _themes.GetAll(), pending);
    }

    /// <summary>
    /// Saves a card chosen in the gallery as the theme of the song or the
    /// sermon: back to the main theme, another shared theme, or a theme of
    /// its own (a design or a ready-made look). The look it already has is
    /// left as it is.
    /// </summary>
    private void SaveChosenLook(Song song, LookChoice? choice)
    {
        if (choice is null || choice.IsSaved)
            return;

        var themes = new SongThemes(_themes, _songs);
        switch (choice.Kind)
        {
            case LookKind.MainTheme:
                NoteAction($"Volver al tema principal en «{song.Title}»");
                themes.FollowMain(song);
                break;
            case LookKind.SharedTheme when choice.ThemeId is int id:
                NoteAction($"Usar el tema «{choice.Name}» en «{song.Title}»");
                themes.Use(song, id);
                break;
            case LookKind.Design or LookKind.Preset:
                NoteAction(song.IsSermon
                    ? $"Cambiar el diseño del sermón «{song.Title}»"
                    : $"Poner la plantilla «{choice.Name}» en «{song.Title}»");
                themes.SaveOwn(song, choice.Theme);
                break;
        }
    }

    /// <summary>
    /// The gallery from the main window (the song's «🎨 Tema» button, the
    /// right click): what is chosen is saved at once. A sermon's design also
    /// recolours and places the titles already written. «Retocar» opens the
    /// theme editor on it afterwards.
    /// </summary>
    private void ChooseLookFor(Song song)
    {
        var request = new LookGalleryRequest
        {
            Title = song.IsSermon ? $"Diseño del sermón «{song.Title}»" : $"Tema de la canción «{song.Title}»",
            IsSermon = song.IsSermon,
            Choices = LookChoicesFor(song, null),
            Slides = GallerySlidesOnGrid(song, out var focus),
            Focus = focus,
        };
        if (_songDesigner.ChooseLook(request) is not { } answer)
            return;

        var choice = answer.Choice;
        if (!choice.IsSaved)
        {
            var before = SongSnapshot.Of(song);
            SaveChosenLook(song, choice);
            if (song.IsSermon && choice.Design is not null)
            {
                foreach (var section in song.Sections)
                {
                    var over = section.GetOverride();
                    section.SetOverride(choice.Dress(over, over, section.Label));
                }

                RememberSongChange(before, "cambiar el diseño");
                NoteAction($"Guardar el sermón «{song.Title}»");
                _songs.Save(song);
            }
        }

        if (answer.Retouch)
            _themeManager.ShowForSong(song);

        ReloadSongKeepingPlace(song.Id);
        StatusText = answer.Retouch || choice.IsSaved
            ? song.IsSermon ? "Tema del sermón actualizado." : "Tema de la canción actualizado."
            : choice.Kind switch
            {
                LookKind.Design => $"El sermón tiene ahora el diseño «{choice.Name}».",
                LookKind.MainTheme => $"«{song.Title}» sigue al tema principal.",
                LookKind.SharedTheme => $"«{song.Title}» usa ahora el tema «{choice.Name}».",
                _ => $"«{song.Title}» tiene ahora su propio tema («{choice.Name}»).",
            };
    }

    /// <summary>
    /// The slides of the open song or sermon to show in the gallery, taken
    /// from the grid (so a song's verses break as they are projected): the
    /// first of each kind and the one marked. A sermon that lacks a title,
    /// points or a verse gets one of example.
    /// </summary>
    private List<GallerySlide> GallerySlidesOnGrid(Song song, out int focus)
    {
        var onGrid = Slides.Where(s => s.SectionId != 0 && !s.IsPage && !s.IsJump).ToList();
        var marked = PreviewSlideIndex >= 0 && PreviewSlideIndex < Slides.Count
            ? onGrid.IndexOf(Slides[PreviewSlideIndex])
            : -1;
        var labels = onGrid.Select(s => (string?)s.Label).ToList();
        var picked = LookSamples.Pick(labels, Math.Max(0, marked), song.IsSermon);

        var slides = picked
            .Select(i => onGrid[i].Slide)
            .Select((content, n) => new GallerySlide(labels[picked[n]] ?? string.Empty, content, content.Override,
                KeepsTheme: content.Override?.Verses is { Look: VerseLook.Bible }))
            .ToList();
        focus = Math.Max(0, picked.ToList().IndexOf(Math.Max(0, marked)));

        if (song.IsSermon)
            GallerySlides.AddSermonExamples(slides, labels, ResolveSongTheme(song), song.Title);
        return slides;
    }
}
