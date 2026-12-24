using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// The gallery of looks of a song or a sermon (10/12/2026): a sermon's
/// designs, a song's themes and ready-made looks, each drawn with the song or
/// the sermon itself. From the main window what is chosen is saved at once;
/// from the editor it waits for «Guardar».
/// </summary>
public partial class MainViewModel
{
    /// <summary>The cards for a song or a sermon, with the one waiting in the editor (if any) marked as on.</summary>
    private IReadOnlyList<LookChoice> LookChoicesFor(Song song, LookChoice? pending, bool qrInEditor = false)
    {
        var saved = ResolveSongTheme(song);
        var state = new SongThemes(_themes, _songs).StateOf(song);
        return song.IsSermon
            ? LookChoices.ForSermon(saved, state == SongThemeState.FollowsMain, pending?.Design,
                OwnSermonDesignSettings.All,
                qrInEditor || song.Sections.Any(s => SermonSlides.FormatOf(s.Label) == SermonFormat.QrAnnouncement))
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
        if (choice.Retouched)
        {
            // «Sin fondo» on the main theme, a shared one or the look it has:
            // a theme of its own, since the shared theme itself is not changed.
            NoteAction(string.Format(Textos.Looks_Accion_SinFondo, choice.Name, song.Title));
            themes.SaveOwn(song, choice.Theme);
            return;
        }

        switch (choice.Kind)
        {
            case LookKind.MainTheme:
                NoteAction(string.Format(Textos.Looks_Accion_TemaPrincipal, song.Title));
                themes.FollowMain(song);
                break;
            case LookKind.SharedTheme when choice.ThemeId is int id:
                NoteAction(string.Format(Textos.Looks_Accion_UsarTema, choice.Name, song.Title));
                themes.Use(song, id);
                break;
            case LookKind.Design or LookKind.OwnDesign or LookKind.Preset:
                NoteAction(song.IsSermon
                    ? string.Format(Textos.Looks_Accion_DisenoSermon, song.Title)
                    : string.Format(Textos.Looks_Accion_Plantilla, choice.Name, song.Title));
                themes.SaveOwn(song, choice.Theme);
                break;
        }
    }

    /// <summary>
    /// The sermon design editor (tanda I) on the sermon's design: the one it
    /// wears, or else the first of the program. What is left is saved as the
    /// sermon's own theme; the slides are dressed by whoever asked. Null when
    /// it was cancelled.
    /// </summary>
    private SermonDesign? EditSermonDesign(Song song, IReadOnlyList<GallerySlide> slides)
    {
        var theme = ResolveSongTheme(song);
        var start = SermonDesign.Of(theme) ?? SermonDesigns.All[0];
        var own = OwnSermonDesignSettings.All;
        var isOwn = !SermonDesigns.Known.Contains(start) && OwnSermonDesigns.Find(own, start) is not null;
        var answer = _songDesigner.EditSermonDesign(new SermonDesignRequest
        {
            Title = string.Format(Textos.Looks_TituloSermon, song.Title),
            Song = song,
            Design = isOwn ? OwnSermonDesigns.Find(own, start)! : start,
            Theme = theme,
            Slides = slides,
            Backdrop = SongBackdropFor(song),
            OwnNames = own.Select(d => d.Name).ToList(),
            IsOwn = isOwn,
        });
        if (answer is null)
            return null;

        var design = answer.Design;
        if (answer.NewName is { } name && OwnSermonDesignSettings.Current is { } store)
        {
            // «Guardar como diseño nuevo» (tanda M): in the gallery of every sermon.
            NoteAction(string.Format(Textos.Looks_Accion_GuardarDiseno, name));
            design = store.Add(design, name, answer.Replace);
        }

        NoteAction(string.Format(Textos.Looks_Accion_Retocar, song.Title));
        new SongThemes(_themes, _songs).SaveOwn(song, design.ApplyTo(theme));
        return design;
    }

    /// <summary>The title, points and verse of a sermon on the grid, for the design editor.</summary>
    private IReadOnlyList<GallerySlide> DesignSlidesOnGrid(Song song)
    {
        var onGrid = Slides.Where(s => s.SectionId != 0 && !s.IsPage && !s.IsJump).ToList();
        return GallerySlidesForDesign.Pick(onGrid.Select(s => (string?)s.Label).ToList(), i => onGrid[i].Slide,
            ResolveSongTheme(song), song.Title);
    }

    /// <summary>
    /// The gallery from the main window (the song's «🎨 Tema» button, the
    /// right click): what is chosen is saved at once. A sermon's design also
    /// recolours and places the titles already written. «Retocar» opens the
    /// theme editor on it afterwards (on a sermon, its design editor).
    /// </summary>
    private void ChooseLookFor(Song song)
    {
        var request = new LookGalleryRequest
        {
            Title = string.Format(song.IsSermon ? Textos.Looks_TituloSermon : Textos.Looks_TituloCancion, song.Title),
            IsSermon = song.IsSermon,
            Choices = LookChoicesFor(song, null),
            Slides = GallerySlidesOnGrid(song, out var focus),
            Focus = focus,
            Canvas = DesignShapes.CanvasFor(song.DesignOnScreenShape),
            Backdrop = SongBackdropFor(song),
        };
        if (_songDesigner.ChooseLook(request) is not { } answer)
            return;

        var choice = answer.Choice;
        var before = SongSnapshot.Of(song);
        var dressed = false;
        if (!choice.IsSaved)
        {
            SaveChosenLook(song, choice);
            if (song.IsSermon && choice.Design is not null)
            {
                foreach (var section in song.Sections)
                {
                    var over = section.GetOverride();
                    section.SetOverride(choice.Dress(over, over, section.Label));
                }

                dressed = true;
            }
        }

        if (answer.Retouch && song.IsSermon)
        {
            if (EditSermonDesign(song, DesignSlidesOnGrid(song)) is { } design)
            {
                foreach (var section in song.Sections)
                    section.SetOverride(SermonSlides.Restyle(section.GetOverride(), section.Label, design));
                dressed = true;
            }
        }
        else if (answer.Retouch)
        {
            _themeManager.ShowForSong(song);
        }

        if (dressed)
        {
            RememberSongChange(before, Textos.Looks_Deshacer);
            NoteAction(string.Format(Textos.Formato_GuardarSermon, song.Title));
            _songs.Save(song);
        }

        ReloadSongKeepingPlace(song.Id);
        StatusText = answer.Retouch || choice.IsSaved
            ? song.IsSermon ? Textos.Looks_DisenoActualizado : Textos.Looks_TemaActualizado
            : choice.Kind switch
            {
                LookKind.Design or LookKind.OwnDesign => string.Format(Textos.Looks_SermonConDiseno, choice.Name),
                LookKind.MainTheme => string.Format(Textos.Looks_SigueTemaPrincipal, song.Title),
                LookKind.SharedTheme => string.Format(Textos.Looks_UsaTema, song.Title, choice.Name),
                _ => string.Format(Textos.Looks_TemaPropio, song.Title, choice.Name),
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
