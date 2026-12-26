using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// A background of its own for the Bible, the way a song can have one: picked
/// once, it goes on the screen by itself when a verse is projected after
/// something else, instead of keeping whatever background was left.
/// </summary>
public sealed partial class MainViewModel
{
    private const string BibleBackgroundKey = "bible.background.mediaid";

    /// <summary>The grid holds Bible verses: where the «🖼 Fondo de la Biblia» button shows.</summary>
    [ObservableProperty]
    private bool _isBibleOpen;

    /// <summary>The small picture of the Bible's own background on that button.</summary>
    [ObservableProperty]
    private object? _bibleBackgroundPicture;

    [ObservableProperty]
    private string _bibleBackgroundLabel = Textos.FondoBiblia_SinFondo;

    [ObservableProperty]
    private string _bibleBackgroundHint = string.Empty;

    [ObservableProperty]
    private bool _bibleHasOwnBackground;

    private int? BibleBackgroundId => int.TryParse(_settings.Get(BibleBackgroundKey), out var id) && id > 0 ? id : null;

    /// <summary>The Bible's own background, if it has one and it is still in the library.</summary>
    public MediaItem? BibleBackgroundMedia =>
        BibleBackgroundId is int id ? _allMedia.FirstOrDefault(m => m.Id == id) : null;

    private void UpdateBibleBackgroundLabel()
    {
        if (BibleBackgroundMedia is { } media)
        {
            BibleHasOwnBackground = true;
            BibleBackgroundPicture = Backdrops.Small(media);
            BibleBackgroundLabel = BibleBackgroundPicture is null ? string.Format(Textos.FondoBiblia_Etiqueta, media.Name) : string.Format(Textos.FondoBiblia_EtiquetaSinIcono, media.Name);
            BibleBackgroundHint = string.Format(Textos.FondoBiblia_Ayuda, media.Name);
        }
        else if (BibleFill is { } fill)
        {
            // Tanda R: the cards draw the colour from the verses' theme.
            BibleHasOwnBackground = true;
            BibleBackgroundPicture = null;
            (BibleBackgroundLabel, BibleBackgroundHint) = SongBackgroundText.BibleWithFill(fill);
        }
        else
        {
            BibleHasOwnBackground = false;
            BibleBackgroundPicture = null;
            BibleBackgroundLabel = Textos.FondoBiblia_SinFondo;
            BibleBackgroundHint = Textos.FondoBiblia_AyudaSinFondo;
        }
    }

    /// <summary>The backgrounds of the library (pictures and videos) by tab, for the «choose a background» menus.</summary>
    /// <remarks>
    /// The ones shown on top of everything are listed too, marked: hiding them
    /// looked like the program had lost them. Picking one says why it can't be.
    /// A tab that goes on top is marked itself; in the others, each media that
    /// goes on top on its own is.
    /// </remarks>
    public IReadOnlyList<(string Tab, bool TabOnTop, IReadOnlyList<(MediaItem Media, bool OnTop)> Items)> BackgroundChoicesByTab() =>
        _allMedia
            .Where(m => m.Type is MediaType.Image or MediaType.Video)
            .GroupBy(m => m.Category, StringComparer.OrdinalIgnoreCase)
            .Select(g => (g.Key,
                IsOnTopMediaTab(g.Key),
                (IReadOnlyList<(MediaItem, bool)>)g
                    .Select(m => (m, Playable(m).Behavior == MediaBehavior.Foreground))
                    .ToList()))
            .ToList();

    /// <summary>
    /// A media that goes on top of everything can't be a background. Said in a
    /// window: in the status bar alone it looked like the program was broken.
    /// </summary>
    private void ExplainWhyNotABackground(MediaItem media, string covered)
    {
        var move = Textos.FondoBiblia_MoveloOtra;
        var fix = IsPresentationTab(media.Category)
            ? string.Format(Textos.FondoBiblia_PestanaEsPresentacion, media.Category, move)
            : TabRule(media.Category).Mode == MediaTabMode.Foreground
                ? string.Format(Textos.FondoBiblia_PestanaPrimerPlano, media.Category, move)
                : Textos.FondoBiblia_ElementoPrimerPlano;

        StatusText = string.Format(Textos.FondoBiblia_NoSePuedeEstado, media.Name, covered);
        Notice.Show(
            string.Format(Textos.FondoBiblia_NoSePuedeAviso, media.Name, covered, fix, Notice.OnTopIconMark),
            Textos.FondoBiblia_NoSePuedeTitulo, NoticeKind.Warning);
    }

    /// <summary>A background picked for the Bible (from the menu of the button over the verses, or a media card's right click).</summary>
    [RelayCommand]
    private void UseMediaAsBibleBackground(MediaItem? media)
    {
        if (media is null)
            return;

        if (media.Type is not (MediaType.Image or MediaType.Video or MediaType.YouTube))
        {
            StatusText = Textos.FondoBiblia_SirveImagen;
            return;
        }

        if (Playable(media).Behavior == MediaBehavior.Foreground)
        {
            ExplainWhyNotABackground(media, Textos.FondoBiblia_ElTexto);
            return;
        }

        NoteAction(string.Format(Textos.FondoBiblia_Accion, media.Name));
        _settings.Set(BibleBackgroundKey, media.Id.ToString());
        var hadFill = DropBibleFill();
        UpdateBibleBackgroundLabel();
        StatusText = string.Format(Textos.FondoBiblia_VaAUsar, media.Name);

        if (hadFill)
            RedrawBiblePassage();

        if (_liveSlideOrigin == SlideOrigin.Bible && _presentation.Background?.Id != media.Id)
        {
            ApplyBackground(media);
            _randomBackgroundId = media.Id;
        }
    }

    [RelayCommand]
    private void UseCurrentBackgroundForBible()
    {
        var current = _presentation.Background;
        var media = current is { Id: > 0 } ? _allMedia.FirstOrDefault(m => m.Id == current.Id) : null;
        if (media is not null && current!.Behavior == MediaBehavior.Foreground)
        {
            ExplainWhyNotABackground(media, Textos.FondoBiblia_ElTexto);
            return;
        }

        if (media is null)
        {
            StatusText = Textos.FondoBiblia_NoHayEnPantalla;
            return;
        }

        UseMediaAsBibleBackground(media);
    }

    [RelayCommand]
    private void RemoveBibleBackground()
    {
        if (BibleBackgroundId is null && BibleFill is null)
            return;

        NoteAction(Textos.Fondo_Accion_QuitarBiblia);
        _settings.Set(BibleBackgroundKey, string.Empty);
        var hadFill = DropBibleFill();
        UpdateBibleBackgroundLabel();
        if (hadFill)
            RedrawBiblePassage();
        StatusText = Textos.FondoBiblia_Quitado;
    }

    /// <summary>Called when a verse goes live after something that was not the Bible: puts the Bible's own background.</summary>
    private void ApplyBibleOwnBackground()
    {
        if (BibleBackgroundMedia is null && BibleFill is not null)
        {
            // Tanda R: its colour or gradient is in the verses; it shows once
            // the background of Medios is taken off.
            Serilog.Log.Information("Fondo propio de color de la Biblia: {Fill}", BibleFill);
            TakeMediaOffForOwnFill();
            return;
        }

        if (BibleBackgroundMedia is not { } media || _presentation.Background?.Id == media.Id)
            return;

        Serilog.Log.Information("Fondo propio de la Biblia: {Media}", media.Name);
        ApplyBackground(media);
        _randomBackgroundId = media.Id;
    }

    // ── Fondo de color o degradé (tanda R) ───────────────────────

    /// <summary>The Bible's own colour or gradient, kept in the settings beside its background of Medios.</summary>
    public BackgroundFill? BibleFill => BackgroundFill.Parse(_settings.Get(BackgroundFill.BibleSettingKey));

    /// <summary>The colour of the letters of the Bible theme, for the picker's preview.</summary>
    public string BibleTextColor => DefaultBibleTheme.TextColor;

    /// <summary>The theme the verses are drawn with: the Bible theme, with its own colour or gradient when it has one.</summary>
    private SlideTheme ShownBibleTheme => BibleFill is { } fill ? fill.Over(DefaultBibleTheme) : DefaultBibleTheme;

    /// <summary>«Color o degradé…» of the Bible's button: the colour or the gradient becomes its own background.</summary>
    public void SetBibleFill(BackgroundFill fill)
    {
        NoteAction(string.Format(Textos.Fondo_Accion_Biblia, fill.Kind, fill.Format()));
        _settings.Set(BibleBackgroundKey, string.Empty);
        _settings.Set(BackgroundFill.BibleSettingKey, fill.Format());
        UpdateBibleBackgroundLabel();
        RedrawBiblePassage();
        if (IsGridOnAir && _liveSlideOrigin == SlideOrigin.Bible)
            TakeMediaOffForOwnFill();
        StatusText = string.Format(Textos.Fondo_BibliaUsara, SongBackgroundText.Described(fill));
    }

    /// <summary>Takes the Bible's own colour or gradient away; true when it had one.</summary>
    private bool DropBibleFill()
    {
        if (BibleFill is null)
            return false;

        _settings.Set(BackgroundFill.BibleSettingKey, string.Empty);
        return true;
    }

    /// <summary>The verses on the grid are drawn again with the Bible's background as it is now.</summary>
    private void RedrawBiblePassage()
    {
        if (_currentPassage is { } passage)
            RebuildSlidesPreservingLive(() => LoadBiblePassage(passage));
    }
}
