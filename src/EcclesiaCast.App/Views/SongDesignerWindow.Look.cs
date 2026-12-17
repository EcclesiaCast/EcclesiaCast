using System.Windows;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.App.Views;

/// <summary>
/// The look of the song or the sermon from its editor: «🎨 Diseño» (a sermon)
/// or «🎨 Tema» (a song) opens the gallery of looks with the slides as they
/// are here, saved or not; what is chosen is drawn at once and saved with
/// «Guardar». «✏ Retocar…» opens the theme editor.
/// </summary>
public partial class SongDesignerWindow
{
    /// <summary>Each slide's own design as it was saved, to go back to it («Como estaba»).</summary>
    private readonly Dictionary<SongSection, SlideOverride?> _savedOverrides = new(ReferenceEqualityComparer.Instance);

    private void SetUpLook()
    {
        for (var i = 0; i < _working.Count; i++)
            _savedOverrides[_working[i]] = _overrides[i];

        SermonLookPanel.Visibility = Visibility.Visible;
        if (_song.IsSermon)
            RetouchButton.Content = "✏ Retocar el diseño…";
        RetouchButton.ToolTip = _song.IsSermon
            ? "Abre el editor del diseño del sermón: el título, los puntos y el versículo, uno por uno (letra, tamaño, color, lugar y fondo)"
            : "Abre el editor de temas sobre el tema de esta canción (letra, colores, fondo); lo que cambies ahí se guarda al cerrarlo";
        LookButton.ToolTip = _song.IsSermon
            ? "Elegí entre los diseños listos viendo el sermón con cada uno. Se ve enseguida y queda al guardar"
            : "Elegí el tema de la canción viendo la canción con cada uno: el principal, tus temas o una plantilla lista. Queda al guardar";
        UpdateLookButton();

        // From the right click on the list: the theme editor opens over the editor, on the slides.
        if (_look!.StartWith == SermonLookStart.Theme)
            ContentRendered += (_, _) => EditTheme();
    }

    /// <summary>«🎨 Diseño: Vino», with the name of the look on now.</summary>
    private void UpdateLookButton()
    {
        if (_look is null)
            return;
        var on = _look.Choices(_look.PendingChoice).FirstOrDefault(c => c.IsOn);
        var what = _song.IsSermon ? "Diseño" : "Tema";
        LookButton.Content = on is null ? $"🎨 {what}…" : $"🎨 {what}: {on.Name}…";
    }

    private void Look_Click(object sender, RoutedEventArgs e) => ChooseLook();

    private void Retouch_Click(object sender, RoutedEventArgs e) => EditTheme();

    /// <summary>
    /// The gallery, on the slides as they are in the editor: the one chosen
    /// here first, and one of each kind. What is chosen is drawn at once.
    /// </summary>
    private void ChooseLook()
    {
        if (_look is null)
            return;
        if (_editing)
            CommitEdit();

        var labels = _working.Select(s => (string?)s.Label).ToList();
        var picked = LookSamples.Pick(labels, Math.Max(0, Selected), _song.IsSermon);
        var slides = picked
            .Select(i => new GallerySlide(_working[i].Label, BuildSlide(i), _savedOverrides.GetValueOrDefault(_working[i]),
                KeepsTheme: !ReferenceEquals(ThemeAt(i), _theme)))
            .ToList();
        if (_song.IsSermon)
            GallerySlides.AddSermonExamples(slides, labels, _theme, _song.Title);

        var answer = _look.ChooseLook(new LookGalleryRequest
        {
            Title = _song.IsSermon ? $"Diseño del sermón «{_song.Title}»" : $"Tema de la canción «{_song.Title}»",
            IsSermon = _song.IsSermon,
            Choices = _look.Choices(_look.PendingChoice),
            Slides = slides,
            Focus = Math.Max(0, picked.ToList().IndexOf(Math.Max(0, Selected))),
            Canvas = _canvas,
            InEditor = true,
            Backdrop = _look.Backdrop,
        });
        if (answer is null)
            return;

        PutLook(answer.Choice);
        if (answer.Retouch)
            EditTheme();
    }

    /// <summary>
    /// Draws the slides with a look from the gallery; it waits for «Guardar».
    /// A sermon's design recolours and places the titles; going back to the
    /// look saved takes the saved colours and places again.
    /// </summary>
    private void PutLook(LookChoice choice)
    {
        _look!.PendingChoice = choice.IsSaved ? null : choice;
        _design = choice.Design;
        _theme = choice.Theme;
        if (_song.IsSermon)
        {
            for (var i = 0; i < _overrides.Count; i++)
            {
                if (_overrides[i]?.Verses is { Look: VerseLook.Bible })
                    continue;
                _overrides[i] = choice.Dress(_overrides[i], _savedOverrides.GetValueOrDefault(_working[i]), _working[i].Label);
            }
        }

        RedrawAll();
        UpdateLookButton();
    }

    /// <summary>
    /// «✏ Retocar»: on a sermon, its design editor (tanda I) over the title,
    /// points and verse as they are here, and the slides are dressed with the
    /// design it leaves; on a song, the theme editor on its theme. Either way
    /// the slides are drawn again with what it leaves.
    /// </summary>
    private void EditTheme()
    {
        if (_look is null)
            return;
        if (_editing)
            CommitEdit();

        if (_song.IsSermon && _look.EditDesign is { } editDesign)
        {
            var labels = _working.Select(s => (string?)s.Label).ToList();
            var slides = GallerySlidesForDesign.Pick(labels, BuildSlide, _theme, _song.Title);
            var pending = _look.PendingChoice;
            var theme = editDesign(pending, slides);
            ApplyShape(DesignShapes.CanvasFor(_song.DesignOnScreenShape));
            if (pending is not null)
                _look.PendingChoice = null; // saved as the theme before the design editor opened
            if (theme is null)
            {
                UpdateLookButton();
                return;
            }

            _theme = theme;
            _design = SermonDesign.Of(theme);
            if (_design is not null)
            {
                for (var i = 0; i < _overrides.Count; i++)
                    _overrides[i] = SermonSlides.Restyle(_overrides[i], _working[i].Label, _design);
            }

            RedrawAll();
            UpdateLookButton();
            return;
        }

        _theme = _look.EditTheme(_look.PendingChoice);
        ApplyShape(DesignShapes.CanvasFor(_song.DesignOnScreenShape));
        _look.PendingChoice = null; // saved as the theme before the theme editor opened
        RedrawAll();
        UpdateLookButton();
    }
}
