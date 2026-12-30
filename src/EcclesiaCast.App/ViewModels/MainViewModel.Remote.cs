using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.App.Remote;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Diagnostics;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Logos;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Performance;
using EcclesiaCast.Core.Playlists;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Remote;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Stage;
using EcclesiaCast.Core.Timing;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Data.Persistence;
using Serilog;

namespace EcclesiaCast.App.ViewModels;

public sealed partial class MainViewModel
{
    // ── Control desde el celular ─────────────────────────────────

    private const string RemotePinKey = "remote.pin";
    private const string RemoteObsPinKey = "remote.obsPin";
    private const string RemoteMusicianPinKey = "remote.musicianPin";
    private const string RemotePortKey = "remote.port";
    private const string RemoteEnabledKey = "remote.enabled";

    private RemoteControlServer? _remote;

    [ObservableProperty]
    private bool _isRemoteRunning;

    /// <summary>
    /// «Transmisión → Salida para OBS o vMix…»: the addresses of the stream's
    /// layers. Turns the server on if it was off and leaves it on, since a
    /// Browser Source in OBS is useless with nobody listening.
    /// </summary>
    [RelayCommand]
    private void OpenBroadcast()
    {
        if (!StartRemote())
        {
            Notice.Show(
                "Puede que otro programa los esté usando.",
                "No se pudo abrir ningún puerto para la salida de OBS",
                NoticeKind.Warning);
            return;
        }

        new Views.BroadcastWindow(_remote!, _settings, newPin => _settings.Set(RemoteObsPinKey, newPin)) { Owner = Application.Current.MainWindow }.ShowDialog();

        // A new PIN for OBS changes the address the TRANSMISIÓN view loads.
        UpdateBroadcastPreview();
    }

    /// <summary>«Transmisión → Estilos de la transmisión…»: the design and the transitions of each layer.</summary>
    [RelayCommand]
    private void OpenBroadcastStyles() =>
        new Views.BroadcastStyleWindow(_settings) { Owner = Application.Current.MainWindow }.ShowDialog();

    /// <summary>
    /// Starts listening. Left on between sessions on purpose: whoever set the
    /// phone up on Sunday shouldn't have to do it again next Sunday.
    /// </summary>
    private bool StartRemote()
    {
        _remote ??= new RemoteControlServer(this);
        if (_remote.IsRunning)
            return true;

        var pin = _settings.Get(RemotePinKey);
        if (!RemotePin.IsValid(pin))
        {
            pin = RemotePin.Generate();
            _settings.Set(RemotePinKey, pin);
        }

        var port = int.TryParse(_settings.Get(RemotePortKey), out var saved) ? saved : 8080;

        // Whoever had OBS set up before the two PINs were split keeps working: the
        // OBS PIN starts equal to the phone's until they ask for another.
        var obsPin = _settings.Get(RemoteObsPinKey);
        if (!RemotePin.IsValid(obsPin))
        {
            obsPin = pin;
            _settings.Set(RemoteObsPinKey, obsPin);
        }

        var musicianPin = _settings.Get(RemoteMusicianPinKey);
        if (!RemotePin.IsValid(musicianPin))
        {
            do { musicianPin = RemotePin.Generate(); } while (musicianPin == pin || musicianPin == obsPin);
            _settings.Set(RemoteMusicianPinKey, musicianPin);
        }
        else if (musicianPin == pin || musicianPin == obsPin)
        {
            do { musicianPin = RemotePin.Generate(musicianPin); } while (musicianPin == pin || musicianPin == obsPin);
            _settings.Set(RemoteMusicianPinKey, musicianPin);
        }

        if (!_remote.Start(port, pin, obsPin, musicianPin))
            return false;

        // Si el puerto elegido estaba ocupado y se usó otro, no se pisa el
        // guardado: la próxima vez se vuelve a intentar con el de siempre, así
        // la dirección pegada en OBS no se corre para siempre.
        if (_remote.Port == port || _settings.Get(RemotePortKey) is null)
            _settings.Set(RemotePortKey, _remote.Port.ToString());
        else
            Log.Warning("El puerto {Wanted} estaba ocupado: se usa el {Used} esta vez", port, _remote.Port);
        _settings.Set(RemoteEnabledKey, "1");
        IsRemoteRunning = true;
        return true;
    }

    /// <summary>Brings the remote back up when it was left on last time.</summary>
    private void RestoreRemote()
    {
        if (_settings.Get(RemoteEnabledKey) != "1")
            return;

        if (StartRemote())
            Log.Information("Control remoto restaurado en {Address}", _remote!.Address);
    }

    /// <summary>Turns the phone remote on and shows how to connect to it.</summary>
    [RelayCommand]
    private void OpenRemote()
    {
        if (!StartRemote())
        {
            Notice.Show(
                "Puede que otro programa los esté usando.",
                "No se pudo abrir ningún puerto para el control remoto",
                NoticeKind.Warning);
            return;
        }

        var window = new Views.RemoteControlWindow(
            _remote!,
            newPin => _settings.Set(RemotePinKey, newPin),
            newPin => _settings.Set(RemoteMusicianPinKey, newPin))
        {
            Owner = Application.Current.MainWindow,
        };
        window.ShowDialog();

        if (window.StopRequested)
        {
            _remote!.Stop();
            _settings.Set(RemoteEnabledKey, "0");
            IsRemoteRunning = false;
            // The TRANSMISIÓN view goes blank; showing it again turns the server back on.
            BroadcastPreviewAddress = null;
            StatusText = "Control desde el celular apagado.";
        }
        else
        {
            StatusText = $"Control desde el celular activo en {_remote!.Address}.";
        }
    }

    /// <summary>Shuts the server down when the app closes.</summary>
    public void StopRemote()
    {
        _remote?.Dispose();
        _remote = null;
        IsRemoteRunning = false;
    }

    RemoteState IRemoteHost.GetState()
    {
        var slides = Slides
            .Where(s => s.JumpTarget is null)
            .Select(s => new RemoteSlide(
                s.Index, s.Label, Shorten(s.Slide.MainText), s.IsLive && IsGridOnAir, s.Page?.Id))
            .ToList();

        var presentations = PresentationsForRemote()
            .Select((p, index) => new RemotePresentation(index, p.Tab, p.Pages))
            .ToList();

        var playlist = PlaylistItems
            .Select((item, index) => new RemotePlaylistItem(
                index,
                item.Caption,
                item.Type switch
                {
                    PlaylistItemType.BiblePassage => "📖",
                    PlaylistItemType.Media => "🎞",
                    PlaylistItemType.Presentation => "📑",
                    _ => "🎵",
                }))
            .ToList();

        return new RemoteState(
            IsProjecting: IsProjecting,
            OutputState: _presentation.State.ToString(),
            SlideLabel: Projection.SlideLabel ?? "En vivo",
            LiveText: Projection.Slide?.MainText ?? string.Empty,
            NextText: Projection.NextSlide?.MainText ?? string.Empty,
            Status: StatusText,
            Slides: slides,
            Playlist: playlist,
            SongTitle: SelectedSong?.Title ?? (IsBibleTabActive ? "Biblia" : "EcclesiaCast"),
            Presentations: presentations,
            // A page (or a media) on the air shows as its poster on the phone,
            // not as the words that were up before it.
            LiveMediaId: OnAir is OnAirSource.Presentation or OnAirSource.Media && LiveMediaId > 0 ? LiveMediaId : null,
            // The page that follows the live one, not one the operator is only looking at.
            NextMediaId: !IsPresentationOpen ? null
                : LiveSlideIndex >= 0 ? Slides.ElementAtOrDefault(LiveSlideIndex + 1)?.Page?.Id
                : PreviewPageMedia?.Id,
            BibleSplit: IsBibleOpen && CanSplitBibleVerses
                ? new RemoteBibleSplit(BibleSplitOn, (int)BibleSplitChars)
                : null);
    }

    RemoteMusicianChart IRemoteHost.GetMusicianChart()
    {
        var setlist = MusicianSetlist();
        var notes = _presentation.StageNotes;
        var song = SelectedSong;
        if (song is null || song.IsSermon)
            return EmptyMusicianChart(setlist, notes);

        var transpose = _currentSongTranspose;
        var sections = song.Sections
            .Select((section, index) =>
            {
                var chart = ChordParser.Parse(section.Text);
                var lines = chart.Lines
                    .Select(line => new RemoteMusicianLine(
                        line.Text,
                        line.Chords
                            .Select(chord => new RemoteMusicianChord(
                                chord.Position,
                                ChordTransposer.Transpose(chord.Chord, transpose),
                                chord.Detail is null
                                    ? null
                                    : ChordParser.TransposeDetail(chord.Detail, transpose),
                                chord.DetailBefore))
                            .ToList()))
                    .ToList();
                return new RemoteMusicianSection(index, section.Label, lines);
            })
            .ToList();

        var activeSlide = IsGridOnAir && LiveSlideIndex >= 0
            ? LiveSlideIndex
            : PreviewSlideIndex;
        var activeSectionId = activeSlide >= 0
            ? Slides.ElementAtOrDefault(activeSlide)?.SectionId ?? 0
            : 0;
        var activeSection = activeSectionId == 0
            ? -1
            : song.Sections.FindIndex(section => section.Id == activeSectionId);

        var key = SongMetadata.NormalizeKey(song.Key);
        return new RemoteMusicianChart(
            song.Id,
            song.Title,
            song.Artist,
            key ?? string.Empty,
            key is null ? string.Empty : ChordTransposer.Transpose(key, transpose),
            song.TimeSignature ?? "4/4",
            song.Bpm,
            SongModes.Normalize(song.Mode) ?? string.Empty,
            song.BeatsPerChord,
            transpose,
            activeSection,
            sections,
            setlist,
            notes);
    }

    private IReadOnlyList<RemoteMusicianSetlistItem> MusicianSetlist() =>
        PlaylistItems
            .Select((item, index) =>
            {
                if (item.Type != PlaylistItemType.Song || item.SongId is not int songId)
                    return null;

                var song = _songs.Get(songId);
                if (song is null || song.IsSermon)
                    return null;

                var originalKey = SongMetadata.NormalizeKey(song.Key);
                return new RemoteMusicianSetlistItem(
                    index,
                    song.Id,
                    song.Title,
                    originalKey ?? string.Empty,
                    originalKey is null
                        ? string.Empty
                        : ChordTransposer.Transpose(originalKey, item.TransposeSemitones),
                    item.TransposeSemitones,
                    index == _currentPlaylistIndex);
            })
            .OfType<RemoteMusicianSetlistItem>()
            .ToList();

    private static RemoteMusicianChart EmptyMusicianChart(
        IReadOnlyList<RemoteMusicianSetlistItem>? setlist = null,
        string? notes = null) =>
        new(0, string.Empty, string.Empty, string.Empty, string.Empty,
            "4/4", null, string.Empty, null, 0, -1, [], setlist ?? [], notes);

    /// <summary>What the last phone search found, so a result can be opened by its place in the list.</summary>
    private IReadOnlyList<SearchHit> _remoteHits = [];

    IReadOnlyList<RemoteHit> IRemoteHost.Search(string query)
    {
        query = query.Trim();
        if (query.Length < 2)
        {
            _remoteHits = [];
            return [];
        }

        // Songs and verses only: a phone has no use for a video in the middle of a search.
        _remoteHits = SearchEverywhere(query[..Math.Min(query.Length, 80)])
            .Where(h => h.Kind is SearchHitKind.Song or SearchHitKind.Verse)
            .Take(30)
            .ToList();

        return _remoteHits
            .Select((h, index) => new RemoteHit(
                index, h.Kind == SearchHitKind.Song ? "song" : "verse", h.Title, h.Detail))
            .ToList();
    }

    /// <summary>The marked tabs that have pages, in the order of the tabs: what the phone offers to open.</summary>
    private List<(string Tab, int Pages)> PresentationsForRemote() =>
        MediaTabs
            .Where(IsPresentationTab)
            .Select(t => (Tab: t, Pages: PresentationPages.For(t, _allMedia).Count))
            .Where(p => p.Pages > 0)
            .ToList();

    IReadOnlyList<RemoteMedia> IRemoteHost.GetMediaList() =>
        _allMedia
            .Where(m => m.Type is MediaType.Image or MediaType.Video && !IsPresentationTab(m.Category))
            // In the order of the folders on the computer, so the drop-down reads the same.
            .OrderBy(m => MediaTabs.IndexOf(m.Category ?? string.Empty) is var at and >= 0 ? at : int.MaxValue)
            .Take(300)
            .Select(m => new RemoteMedia(m.Id, m.Name, m.Type == MediaType.Video ? "video" : "image", m.Category ?? string.Empty,
                IsOnTopMediaTab(m.Category)))
            .ToList();

    string? IRemoteHost.GetThumbnailPath(int mediaId)
    {
        var poster = _allMedia.FirstOrDefault(m => m.Id == mediaId)?.ThumbnailPath;
        if (string.IsNullOrWhiteSpace(poster) || !File.Exists(poster))
            return null;

        // Only what the program itself drew into its posters folder: whatever
        // else a media's poster field might point to is not for the network.
        var folder = Path.GetFullPath(MediaThumbnails.Directory).TrimEnd('\\') + "\\";
        return Path.GetFullPath(poster).StartsWith(folder, StringComparison.OrdinalIgnoreCase) ? poster : null;
    }

    /// <summary>
    /// What the streaming page draws: the words as the congregation sees
    /// them, with the theme's styling, and nothing else. Clear, Black and
    /// Logo all mean "no words on screen" here — a clean feed follows the
    /// projector rather than second-guessing it.
    /// </summary>
    RemoteOutput IRemoteHost.GetOutput(OutputChannel channel)
    {
        var slide = Projection.Slide;
        var theme = slide?.Theme ?? SlideTheme.Fallback;
        var over = slide?.Override;
        var countdown = _presentation.Countdown;

        // Each page of the stream shows only its own kind of thing: the words
        // of a verse go to the Bible page and nowhere else, a sermon to its own
        // page, and so on. The page with everything shows what is ticked in
        // «Salida para OBS o vMix» (all of it unless the operator unticked some).
        var parts = OutputChannels.Parts(channel, OnAir, _liveIsSermon, GeneralOutputSettings.Current);
        var belongs = parts.Words;
        var overlays = parts.Overlays;
        var style = StyleOf(channel);

        // What the operator left off the stream goes to none of the pages.
        var content = StreamContent;
        var onAir = OnAir;
        var let = content.Lets(onAir, IsOnAirMediaInStreamTab());
        var overlayText = content.Overlay ? _presentation.OverlayMessage ?? string.Empty : string.Empty;
        if (!content.Countdown)
            countdown = null;

        // The plate has a page of its own (and the one with everything); the
        // others keep their words back while it is up.
        var onStream = IsProjecting ? _presentation.NamePlate : null;
        var plate = parts.DrawsPlate ? onStream : null;
        var plateFile = plate is null ? null : ((IRemoteHost)this).GetNamePlateFile();
        var cover = parts.CoveredByPlate ? onStream : null;

        // The page of the plates gets the «aviso al pie» too, unseen: it only
        // needs to know how high to sit.
        // So does the page with everything when it draws the plate but the
        // announcements go on a layer of their own.
        var liftsPlate = channel == OutputChannel.Plates || (parts.DrawsPlate && !overlays);
        var transitions = BroadcastTransitionSettings.Current;
        var countdownFile = overlays && countdown is not null ? CountdownBackdropFile() : null;

        // A sermon's slide has its title or reference in boxes of their own, which
        // the stream (a page of text) does not draw: its words go out whole, top
        // to bottom, with no marks (they count from the start of the main text).
        var withBoxes = OnAir == OnAirSource.Song && _liveIsSermon
                        && over?.TextBoxes.Any(b => !string.IsNullOrWhiteSpace(b.Text)) == true;
        var streamMain = withBoxes
            ? SermonSlides.CardText(slide?.MainText ?? string.Empty, over)
            : slide?.MainText ?? string.Empty;

        return new RemoteOutput(
            // With a picture, a video or a web page alone on the screen the
            // words are under it: the stream does not bring them back.
            // Nor under a countdown that goes only to the stream, while the
            // projector keeps them.
            ShowText: belongs && let && OutputChannels.HasWords(onAir) && slide is not null
                      && !(overlays && countdown is not null),
            MainText: streamMain,
            SecondaryText: slide?.SecondaryText ?? string.Empty,
            Caption: theme.ShowCaption ? slide?.Caption ?? string.Empty : string.Empty,
            Overlay: overlays || liftsPlate ? overlayText : string.Empty,
            OverlayHidden: !overlays && liftsPlate,
            Countdown: overlays ? countdown?.Format(DateTimeOffset.Now) ?? string.Empty : string.Empty,
            CountdownHeading: !overlays || countdown is null || countdown.HasFinished(DateTimeOffset.Now)
                ? string.Empty
                : countdown.Heading,
            FontFamily: over?.FontFamily ?? theme.FontFamily,
            FontSize: over?.FontSize ?? theme.MaxFontSize,
            Bold: over?.Bold ?? theme.Bold,
            Italic: over?.Italic ?? theme.Italic,
            Color: over?.TextColor ?? theme.TextColor,
            OutlineColor: over?.OutlineColor ?? theme.OutlineColor,
            OutlineWidth: over?.OutlineWidth ?? theme.OutlineWidth,
            AlignH: (over?.AlignH ?? theme.AlignH).ToString().ToLowerInvariant(),
            AlignV: (over?.AlignV ?? theme.AlignV).ToString().ToLowerInvariant(),
            MainMarks: withBoxes ? [] : Marks(_presentation.Highlight.Resolve(slide?.MainText)),
            SecondaryMarks: Marks(_presentation.Highlight.Resolve(slide?.SecondaryText, includeSpans: false)),
            Media: parts.Media && let ? OnAirMedia() : null,
            Style: channel != OutputChannel.Plates && style is { FollowProjector: false }
                ? style with { BackgroundFile = Path.GetFileName(style.BackgroundFile) }
                : null,
            Blank: _presentation.State != OutputState.Content,
            Label: OnAir switch
            {
                OnAirSource.Song => (Projection.SlideLabel ?? string.Empty).ToUpperInvariant(),
                OnAirSource.Bible => slide?.Caption ?? string.Empty,
                _ => string.Empty,
            },
            PlateName: plate?.Name ?? string.Empty,
            PlateRole: plate?.Role ?? string.Empty,
            PlateImage: plateFile is null ? string.Empty
                : plate!.Look.Design != NamePlateDesign.Classic ? "arte"
                : NamePlateMedia.IsVideo(plateFile) ? "video" : "imagen",
            PlateImageKey: plateFile is null ? string.Empty : PlateFileKey(plateFile),
            PlateImageRight: plate?.ImageRight == true,
            PlateAnimation: plate?.Look.Enter switch
            {
                NamePlateAnimation.Rise => "subir",
                NamePlateAnimation.Wipe => "persiana",
                NamePlateAnimation.Fade => "aparecer",
                _ => "deslizar",
            },
            PlateStyle: plate?.Look,
            PlateCover: cover is not null,
            PlateCoverMs: cover?.Look.ExitMs ?? 0,
            Transitions: transitions == BroadcastTransitions.Default ? null : transitions,
            // Whose transitions the words take: the page with everything takes
            // the ones of what is on the screen.
            Layer: LayerName(LayerOf(channel)),
            // The countdown's look, and its background when it carries one.
            CountdownStyle: overlays && countdown is not null ? countdown.Style.Normalized() : null,
            CountdownBackdrop: countdownFile is null ? string.Empty : NamePlateMedia.IsVideo(countdownFile) ? "video" : "imagen",
            CountdownBackdropKey: countdownFile is null ? string.Empty : PlateFileKey(countdownFile));

        // The page asks for the picture again only when it is another file.
        static string PlateFileKey(string file) =>
            $"{Path.GetFileName(file).GetHashCode():x}-{new FileInfo(file).Length}";

        static IReadOnlyList<int[]> Marks(IReadOnlyList<TextSpan> spans) =>
            spans.Select(s => new[] { s.Start, s.Length }).ToList();
    }

    /// <summary>
    /// The picture or video that is alone on the screen right now, if it is one
    /// of the library's (a photo of a web page, a logo or a captured window has
    /// no file to hand over). The page draws it behind the words, fitted the
    /// way the projector fits it.
    /// </summary>
    private RemoteOutputMedia? OnAirMedia()
    {
        if (OnAir is not (OnAirSource.Media or OnAirSource.Presentation)
            || _presentation.Background is not { Id: > 0 } media
            || media.Type is not (MediaType.Image or MediaType.Video)
            || ((IRemoteHost)this).GetMediaFile(media.Id) is null)
            return null;

        return new RemoteOutputMedia(
            media.Id,
            media.Type == MediaType.Video ? "video" : "image",
            media.Scaling switch
            {
                MediaScaling.Fit => "contain",
                MediaScaling.Stretch => "fill",
                _ => "cover",
            },
            Loop: media.Type == MediaType.Video && media.EndBehavior == VideoEndBehavior.Loop,
            Backdrop: media.Scaling == MediaScaling.Fit && (media.FillsWithSelf || media.FillsWithOwnVideo),
            // The framing of its «Propiedades», with the limits the projector puts on it.
            Zoom: Math.Clamp(media.Zoom <= 0 ? 1 : media.Zoom, 0.1, 4),
            OffsetX: Math.Clamp(media.OffsetX, -MediaFraming.MaxOffset, MediaFraming.MaxOffset),
            OffsetY: Math.Clamp(media.OffsetY, -MediaFraming.MaxOffset, MediaFraming.MaxOffset),
            FrameWidth: media.HasFrame ? media.FrameWidth!.Value : 0,
            FrameHeight: media.HasFrame ? media.FrameHeight!.Value : 0);
    }

    /// <summary>
    /// The design a layer of the stream is drawn with. The page with everything
    /// takes the one of whatever is on air (the Bible, a song, or the rest).
    /// </summary>
    private BroadcastStyle StyleOf(OutputChannel channel) => BroadcastStyleSettings.Current.For(LayerOf(channel));

    /// <summary>The layer a page is: the page with everything is the one of whatever is on air (the Bible, a song, a sermon or the rest).</summary>
    private OutputChannel LayerOf(OutputChannel channel) => channel != OutputChannel.All
        ? channel
        : OutputChannels.LayerOf(OnAir, _liveIsSermon);

    /// <summary>How the page names a layer in the transitions it is sent (the sermons move as the songs).</summary>
    private static string LayerName(OutputChannel layer) => layer switch
    {
        OutputChannel.Bible => "bible",
        OutputChannel.Songs or OutputChannel.Sermons => "songs",
        _ => "announcements",
    };

    string? IRemoteHost.GetBackgroundFile(OutputChannel channel)
    {
        var style = StyleOf(channel);
        var path = style.BackgroundFile;
        return !style.FollowProjector
               && style.Background == BroadcastBackground.File
               && !string.IsNullOrWhiteSpace(path)
               && StreamableExtensions.Contains(Path.GetExtension(path))
               && File.Exists(path)
            ? path
            : null;
    }

    /// <summary>The kinds of file the stream page may be handed: what a browser plays.</summary>
    private static readonly HashSet<string> StreamableExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp", ".mp4", ".m4v", ".webm", ".mov",
    };

    string? IRemoteHost.GetCountdownBackdropFile() => CountdownBackdropFile();

    string? IRemoteHost.GetNamePlateFile() =>
        _presentation.NamePlate is { } shown && shown.Look.Design != NamePlateDesign.Classic
            ? NamePlateArtFile(shown)
            : _presentation.NamePlate?.ImagePath is { } path
        && StreamableExtensions.Contains(Path.GetExtension(path))
        && File.Exists(path)
            ? path
            : null;

    private (string Key, string Path)? _plateArtFile;

    /// <summary>
    /// The stream page does not draw the ready designs: it gets the projector's
    /// own drawing as a picture, made again only when the plate or its style change.
    /// </summary>
    private string? NamePlateArtFile(NamePlate plate)
    {
        var style = plate.Look.Clamped();
        var picture = plate.HasImage && File.Exists(plate.ImagePath) ? File.GetLastWriteTimeUtc(plate.ImagePath!).Ticks : 0;
        var key = $"{System.Text.Json.JsonSerializer.Serialize(plate)}{System.Text.Json.JsonSerializer.Serialize(style)}{picture}";
        if (_plateArtFile is { } made && made.Key == key && File.Exists(made.Path))
            return made.Path;

        try
        {
            var name = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key)))[..16];
            var path = Path.Combine(Path.GetTempPath(), $"ecclesiacast-placa-{name}.png");
            Controls.NamePlateArt.SavePng(plate, style, path);
            if (_plateArtFile is { } old && old.Path != path)
                File.Delete(old.Path);
            _plateArtFile = (key, path);
            return path;
        }
        catch (Exception ex)
        {
            Serilog.Log.Warning(ex, "No se pudo armar la imagen de la placa para la transmisión");
            return null;
        }
    }

    string? IRemoteHost.GetMediaFile(int mediaId)
    {
        var media = _allMedia.FirstOrDefault(m => m.Id == mediaId);
        if (media is null || media.Type is not (MediaType.Image or MediaType.Video))
            return null;

        var path = media.Path;
        return !string.IsNullOrWhiteSpace(path)
               && StreamableExtensions.Contains(Path.GetExtension(path))
               && File.Exists(path)
            ? path
            : null;
    }

    void IRemoteHost.Execute(string action, int? index)
    {
        switch (action)
        {
            case "next": NextSlide(); break;
            case "prev": PreviousSlide(); break;
            case "clear": ToggleClear(); break;
            case "black": ToggleBlack(); break;
            case "logo": ToggleLogo(); break;
            case "output": ToggleOutput(); break;
            case "nobackground": ClearBackground(); break;
            case "versesplit" when index is int split: SetBibleSplitFromRemote(split); break;
            case "media" when index is int mediaId
                              && _allMedia.FirstOrDefault(m => m.Id == mediaId) is { Type: MediaType.Image or MediaType.Video } chosen
                              && !IsPresentationTab(chosen.Category):
                // A background or an announcement picked on the phone goes on screen like a click on its card.
                ProjectMedia(chosen);
                break;
            case "slide" when index is int slide: GoLiveSlide(slide); RememberLiveVerse(slide); break;
            case "presentation" when index is int shown:
                // The phone opens it on the computer: the pages come back with the next poll.
                if (PresentationsForRemote() is var offered && shown >= 0 && shown < offered.Count)
                    OpenPresentation(offered[shown].Tab, null);
                break;
            case "hit" when index is int hit && hit >= 0 && hit < _remoteHits.Count:
                // Loaded, not projected: its slides come back with the next poll for the phone to pick.
                OpenSearchHit(_remoteHits[hit]);
                break;
            case "playlist" when index is int item && item >= 0 && item < PlaylistItems.Count:
                ProjectPlaylistItem(PlaylistItems[item]);
                break;
            default:
                Log.Debug("El celular pidió una acción desconocida: {Action}", action);
                break;
        }
    }

    /// <summary>Slide previews travel on every poll, so they are kept short.</summary>
    private static string Shorten(string text)
    {
        var single = text.Replace('\n', ' ').Replace('\r', ' ').Trim();
        return single.Length <= 70 ? single : single[..70] + "…";
    }
}
