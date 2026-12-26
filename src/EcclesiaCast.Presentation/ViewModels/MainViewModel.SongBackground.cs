using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// A background of its own for each song (GitHub #32): picked once, it goes on
/// the screen by itself every time the song does, instead of keeping the
/// previous song's background and changing it by hand.
/// </summary>
public sealed partial class MainViewModel
{
    /// <summary>The open song, when the grid shows one: the one «Usar como fondo de…» is for.</summary>
    public Song? SongForBackground => IsSongOpen ? SelectedSong : null;

    /// <summary>The small picture of the song's own background on that button; null shows the 🖼 of the label.</summary>
    [ObservableProperty]
    private object? _songBackgroundPicture;

    private IBackdropPictures? _backdrops;

    /// <summary>The pictures of the own backgrounds, as this system makes them.</summary>
    private IBackdropPictures Backdrops => _backdrops ??= PlatformServices.Backdrops ?? new PosterBackdropPictures(_images);

    /// <summary>«Fondo: Atardecer» (beside its picture) or «🖼 Sin fondo propio», over the slides.</summary>
    [ObservableProperty]
    private string _songBackgroundLabel = Textos.FondoCancion_SinFondo;

    [ObservableProperty]
    private string _songBackgroundHint = string.Empty;

    [ObservableProperty]
    private bool _songHasOwnBackground;

    /// <summary>
    /// What the cards of the grid show behind the words: the open song's own
    /// background, or the Bible's, as the screen will. Null leaves the theme's
    /// picture or colour (a song without its own keeps whatever is on screen,
    /// which the card cannot know).
    /// </summary>
    public object? SlideCardBackdrop =>
        IsSongOpen ? _songCardBackdrop : IsBibleOpen ? BibleBackgroundPicture : null;

    /// <summary>
    /// The open song's own background for the cards: the picture, or a frame of
    /// the video taken a little into it (tanda I: with only the poster, often
    /// missing or black, the cards of a song with a video came out black).
    /// </summary>
    private object? _songCardBackdrop;

    private void SetSongCardBackdrop(object? picture)
    {
        _songCardBackdrop = picture;
        OnPropertyChanged(nameof(SlideCardBackdrop));
    }

    /// <summary>The picture of a song's own background (null without one), for the gallery of looks.</summary>
    /// <remarks>A colour or a gradient of its own (tanda R) goes as a picture of it too.</remarks>
    private object? SongBackdropFor(Song song) =>
        OwnBackgroundOf(song) is { } media ? Backdrops.Backdrop(media)
        : FillOf(song) is { } fill ? Backdrops.Fill(fill)
        : null;

    /// <summary>A song's own colour or gradient (tanda R), if it has one.</summary>
    private static BackgroundFill? FillOf(Song? song) => BackgroundFill.Parse(song?.BackgroundFill);

    /// <summary>
    /// The theme a song's slides are drawn with: its theme, with its own
    /// colour or gradient in place of the theme's background when it has one
    /// (the screen, the preview, EN VIVO and the cards of the grid all draw
    /// the slides). The theme itself keeps its background.
    /// </summary>
    private SlideTheme ShownSongTheme(Song song) =>
        FillOf(song) is { } fill ? fill.Over(ResolveSongTheme(song)) : ResolveSongTheme(song);

    partial void OnBibleBackgroundPictureChanged(object? value) =>
        OnPropertyChanged(nameof(SlideCardBackdrop));

    partial void OnIsSongOpenChanged(bool value) => OnPropertyChanged(nameof(SlideCardBackdrop));

    /// <summary>The media a song's own background points at, if it is still in the library.</summary>
    private MediaItem? OwnBackgroundOf(Song? song) =>
        song?.BackgroundMediaId is int id ? _allMedia.FirstOrDefault(m => m.Id == id) : null;

    private void UpdateSongBackgroundLabel()
    {
        var song = SelectedSong;
        if (OwnBackgroundOf(song) is { } media)
        {
            SongHasOwnBackground = true;
            SongBackgroundPicture = Backdrops.Small(media);
            var songId = song!.Id;
            SetSongCardBackdrop(Backdrops.Backdrop(media, frame =>
            {
                // The frame of the video is ready: only if the same song is still open.
                if (SelectedSong?.Id == songId && OwnBackgroundOf(SelectedSong)?.Id == media.Id)
                    SetSongCardBackdrop(frame);
            }));
            SongBackgroundLabel = SongBackgroundPicture is null ? string.Format(Textos.FondoCancion_Etiqueta, media.Name) : string.Format(Textos.FondoCancion_EtiquetaSinIcono, media.Name);
            SongBackgroundHint = string.Format(Textos.FondoCancion_Ayuda, media.Name);
        }
        else if (song is not null && FillOf(song) is { } fill)
        {
            // Tanda R: the cards draw the colour from the slides' theme.
            SongHasOwnBackground = true;
            SongBackgroundPicture = null;
            SetSongCardBackdrop(null);
            (SongBackgroundLabel, SongBackgroundHint) = SongBackgroundText.WithFill(fill, song.IsSermon);
        }
        else
        {
            SongHasOwnBackground = false;
            SongBackgroundPicture = null;
            SetSongCardBackdrop(null);
            // Tanda M: a sermon whose design (or a song whose own theme) brings
            // a colour, a gradient or a picture says so, not «Sin fondo propio».
            var (label, hint) = song is null
                ? (Textos.FondoCancion_SinFondo, string.Empty)
                : SongBackgroundText.WithoutMedia(ResolveSongTheme(song), song.IsSermon,
                    new Core.Themes.SongThemes(_themes, _songs).StateOf(song));
            SongBackgroundLabel = label;
            SongBackgroundHint = hint;
        }
    }

    /// <summary>Right click on a media card → «Usar como fondo de «…»».</summary>
    [RelayCommand]
    private void UseMediaAsSongBackground(MediaItem? media)
    {
        if (SongForBackground is not { } song || media is null)
            return;

        if (media.Type is not (MediaType.Image or MediaType.Video or MediaType.YouTube))
        {
            StatusText = Textos.FondoCancion_SirveImagen;
            return;
        }

        if (Playable(media).Behavior == MediaBehavior.Foreground)
        {
            ExplainWhyNotABackground(media, Textos.FondoDiapositiva_LaLetra);
            return;
        }

        SetSongBackground(song, media);
    }

    /// <summary>The button over the slides → «Usar el fondo que está en pantalla».</summary>
    [RelayCommand]
    private void UseCurrentBackgroundForSong()
    {
        if (SongForBackground is not { } song)
            return;

        var current = _presentation.Background;
        var media = current is { Id: > 0 } ? _allMedia.FirstOrDefault(m => m.Id == current.Id) : null;
        if (media is not null && current!.Behavior == MediaBehavior.Foreground)
        {
            ExplainWhyNotABackground(media, Textos.FondoDiapositiva_LaLetra);
            return;
        }

        if (media is null || media.Type is not (MediaType.Image or MediaType.Video or MediaType.YouTube))
        {
            StatusText = Textos.FondoDiapositiva_NoHayEnPantalla;
            return;
        }

        SetSongBackground(song, media);
    }

    [RelayCommand]
    private void RemoveSongBackground()
    {
        if (SongForBackground is not { } song || (song.BackgroundMediaId is null && song.BackgroundFill is null))
            return;

        NoteAction(string.Format(Textos.Fondo_Accion_Quitar, song.Title));
        _songs.SetBackground(song.Id, null);
        song.BackgroundMediaId = null;
        var hadFill = DropSongFill(song);
        UpdateSongBackgroundLabel();
        if (hadFill)
            ReloadSongKeepingPlace(song.Id);
        StatusText = string.Format(Textos.FondoCancion_Quitado, song.Title);
    }

    private void SetSongBackground(Song song, MediaItem media)
    {
        NoteAction(string.Format(Textos.Fondo_Accion_Propio, song.Title, media.Name));
        _songs.SetBackground(song.Id, media.Id);
        song.BackgroundMediaId = media.Id;
        var hadFill = DropSongFill(song);
        UpdateSongBackgroundLabel();
        if (hadFill)
            ReloadSongKeepingPlace(song.Id);
        StatusText = string.Format(Textos.FondoCancion_VaAUsar, song.Title, media.Name);

        // The song is on the screen right now: the background changes now too.
        if (IsGridOnAir && _presentation.Background?.Id != media.Id)
        {
            _songBackgroundRunId = song.Id;
            ApplyBackground(media);
            _randomBackgroundId = media.Id;
        }
    }

    /// <summary>The last song that went on the screen, so its own background is put once per turn.</summary>
    private int _songBackgroundRunId;

    /// <summary>
    /// Called as a slide of a song goes live. The first slide of the song's
    /// turn puts its own background (a background changed by hand meanwhile is
    /// respected until the next song). True when the song has one, so no random
    /// background is drawn for it. With <paramref name="put"/> false (the
    /// slide brings a background of its own) it only keeps count.
    /// </summary>
    private bool ApplySongOwnBackground(bool put = true)
    {
        if (SelectedSong is not { } song)
            return false;

        var firstSlide = song.Id != _songBackgroundRunId;
        _songBackgroundRunId = song.Id;

        if (OwnBackgroundOf(song) is not { } media)
        {
            // Tanda R: a colour or a gradient of its own is in the slides;
            // it shows once the background of Medios is taken off.
            if (FillOf(song) is null)
                return false;
            if (firstSlide && put)
            {
                Log.Information("Fondo propio de color de «{Song}»: {Fill}", song.Title, song.BackgroundFill);
                TakeMediaOffForOwnFill();
            }

            return true;
        }

        if (!firstSlide || !put)
            return true;

        if (_presentation.Background?.Id != media.Id)
        {
            Log.Information("Fondo propio de la canción «{Song}»: {Media}", song.Title, media.Name);
            ApplyBackground(media);
        }

        // Counted as a drawn background: «al azar por canción» may replace it
        // when the next song (without one of its own) comes.
        _randomBackgroundId = media.Id;
        return true;
    }

    // ── Fondo de color o degradé (tanda R) ───────────────────────

    /// <summary>The open song's or sermon's own colour or gradient, for the picker to start from.</summary>
    public BackgroundFill? SongFill => FillOf(SongForBackground);

    /// <summary>The colour of the letters of the open song, for the picker's preview.</summary>
    public string? SongTextColor => SongForBackground is { } song ? ResolveSongTheme(song).TextColor : null;

    /// <summary>
    /// «Color o degradé…» of the button over the slides: the colour or the
    /// gradient becomes the song's own background, in place of a picture or a
    /// video of its own. When the song is on the screen it shows at once.
    /// </summary>
    public void SetSongFill(BackgroundFill fill)
    {
        if (SongForBackground is not { } song)
            return;

        var text = fill.Format();
        NoteAction(string.Format(Textos.Fondo_Accion_Propio, song.Title, $"{fill.Kind} {text}"));
        _songs.SetBackground(song.Id, null);
        song.BackgroundMediaId = null;
        _songs.SetBackgroundFill(song.Id, text);
        song.BackgroundFill = text;

        var onAir = IsGridOnAir && _liveSlideOrigin == SlideOrigin.Song;
        ReloadSongKeepingPlace(song.Id);
        UpdateSongBackgroundLabel();
        if (onAir)
        {
            _songBackgroundRunId = song.Id;
            TakeMediaOffForOwnFill();
        }

        StatusText = string.Format(song.IsSermon ? Textos.Fondo_SermonUsara : Textos.Fondo_CancionUsara,
            song.Title, SongBackgroundText.Described(fill));
    }

    /// <summary>Takes a song's own colour or gradient away; true when it had one.</summary>
    private bool DropSongFill(Song song)
    {
        if (song.BackgroundFill is null)
            return false;

        _songs.SetBackgroundFill(song.Id, null);
        song.BackgroundFill = null;
        return true;
    }

    /// <summary>
    /// A colour or a gradient of its own (a song's, a sermon's or the
    /// Bible's) goes on the screen: the picture or the video of Medios that
    /// covers it is taken off, as «Sacar el fondo» does, so it shows.
    /// </summary>
    private void TakeMediaOffForOwnFill()
    {
        if (_presentation.Background is null)
            return;

        StopAfterImageTimer();
        _mediaUnderQuickText = null;
        _presentation.SetBackground(null);
        _randomBackgroundId = 0;
        if (_presentation.State == OutputState.Clear && _presentation.CurrentSlide is not null)
            _presentation.ToggleClear();
    }
}
