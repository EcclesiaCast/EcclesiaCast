using System.IO;
using System.Reflection;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Playlists;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Core.Timing;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using Microsoft.Data.Sqlite;

namespace EcclesiaCast.ScreenSamples;

/// <summary>
/// The main window's sample (batch 19), as Presentation.Tests' ViewModelWorld
/// builds it: a real library in a temporary folder of its own and made-up
/// platform services, so the two benches draw the same program. Nothing is
/// started: the settings never say «remote.enabled» (no server, no port), the
/// timers only tick by hand, the updates and YouTube are stand-ins (no
/// internet) and <see cref="Dispose"/> calls StopRemote all the same, as
/// ProgramTests does. The person's library is never read: the folder is a new
/// temporary one.
/// </summary>
internal sealed class MainWindowSamples : IDisposable
{
    /// <summary>The song that is open, with its first slide on the output.</summary>
    public const string SongTitle = "Cuán grande es Él";

    /// <summary>Words of two slides of that song, for «Buscar en la letra» (batch 20).</summary>
    public const string LyricsWords = "las";

    /// <summary>The playlist with one item of each kind (batch 20); it is the one chosen.</summary>
    public const string PlaylistName = "Domingo 7 de diciembre";

    /// <summary>A playlist with nothing in it.</summary>
    public const string EmptyPlaylistName = "Reunión de jóvenes";

    /// <summary>The time of the sample video, for the controls under LIVE.</summary>
    public const string VideoTime = "0:42 / 3:10";

    /// <summary>The second Bible of the sample (batch 21a).</summary>
    public const string SecondVersionName = "Sagradas Escrituras 1569";

    /// <summary>Words of two verses of the toy Bible, for the search by text (batch 21a).</summary>
    public const string BibleWords = "?mundo";

    /// <summary>Where the program keeps the history of the Bible (MainViewModel's «bible.history»).</summary>
    private const string BibleHistoryKey = "bible.history";

    private readonly string _folder;
    private readonly IPlatformPaths? _pathsBefore;
    private readonly IVideoEngine? _videoBefore;
    private MainViewModel? _vm;

    /// <param name="library">False for a program with no songs and no playlist yet.</param>
    public MainWindowSamples(bool library = true)
    {
        var (folder, database) = DesignSamples.NewLibrary();
        _folder = folder;
        Database = database;
        Settings = new SqliteSettingsStore(database);
        Songs = new SongRepository(database);
        Themes = new ThemeRepository(database);
        ThemeSeeder.EnsureDefaults(Themes, Settings);
        _hasSongs = library;

        if (library)
            FillLibrary();

        _pathsBefore = PathsBefore();
        _videoBefore = PlatformServices.Video;
    }

    private readonly bool _hasSongs;

    /// <summary>
    /// Three songs, a Bible of toy with three verses, one video (a copy of the
    /// bench's, in the temporary folder) and two playlists: one with an item of
    /// each kind and an empty one.
    /// </summary>
    private void FillLibrary()
    {
        var song = Songs.Save(Song(SongTitle, "Carl Boberg",
            ("Estrofa 1", "Señor, mi Dios, al contemplar los cielos\nel firmamento y las estrellas mil"),
            ("Coro", "Mi corazón entona la canción:\n¡cuán grande es Él, cuán grande es Él!"),
            ("Estrofa 2", "Al recorrer los montes y los valles\ny ver las bellas flores al pasar")));
        Songs.Save(Song("Renuévame", "Marcos Witt",
            ("Estrofa", "Renuévame, Señor Jesús\nya no quiero ser igual")));
        Songs.Save(Song("Sublime gracia", "John Newton",
            ("Estrofa", "Sublime gracia del Señor\nque a mí, pecador, salvó")));
        // Two sermons: only the «Sermones» tab lists them.
        foreach (var title in new[] { "Preparados para servir", "La gracia que nos sostiene" })
        {
            var sermon = new Song { Title = title, IsSermon = true };
            sermon.Sections = [SermonSlides.Create(SermonFormat.Title, "#FFFFFF", title)];
            Songs.Save(sermon);
        }

        var bibles = new BibleRepository(Database);
        var bible = bibles.Import("Reina-Valera 1909", "RV1909", "es", new ParsedBible(
        [
            new ParsedBook(1, "Génesis",
            [
                new ParsedVerse(1, 1, "En el principio crió Dios los cielos y la tierra."),
                new ParsedVerse(1, 2, "Y la tierra estaba desadornada y vacía."),
                new ParsedVerse(2, 1, "Y fueron acabados los cielos y la tierra."),
            ]),
            new ParsedBook(43, "Juan",
            [
                new ParsedVerse(1, 1, "En el principio era el Verbo."),
                new ParsedVerse(3, 16, "Porque de tal manera amó Dios al mundo."),
                new ParsedVerse(3, 17, "Porque no envió Dios á su Hijo para que condene al mundo."),
                new ParsedVerse(3, 18, "El que en él cree, no es condenado."),
            ]),
        ]));
        // A second version, for the opened list with two of them active (batch 21a).
        bibles.Import(SecondVersionName, "SE1569", "es", new ParsedBible(
        [
            new ParsedBook(43, "Juan",
            [
                new ParsedVerse(3, 16, "Porque de tal manera amó Dios al mundo."),
            ]),
        ]));
        // Two verses projected before, newest first (the history of the Bible).
        Settings.Set(BibleHistoryKey, BibleHistoryList.Serialize(
        [
            new BibleHistoryEntry(43, 3, 16, null, bible.Id, "RV1909", null, new DateTimeOffset(2026, 12, 6, 10, 30, 0, TimeSpan.Zero)),
            new BibleHistoryEntry(1, 1, 1, 2, bible.Id, "RV1909", null, new DateTimeOffset(2026, 12, 6, 10, 20, 0, TimeSpan.Zero)),
        ]));

        var video = Path.Combine(_folder, "Olas.mp4");
        File.Copy(Path.Combine(TestMediaFolder(), "prueba-3s.mp4"), video);
        var mediaRepository = new MediaRepository(Database);
        var media = mediaRepository.Add(new MediaItem { Name = "Olas", Path = video, Type = MediaType.Video });
        FillMediaBar(mediaRepository);

        FillTextTools();

        var playlists = new PlaylistRepository(Database);
        playlists.Save(new Playlist
        {
            Name = PlaylistName,
            Items =
            [
                new PlaylistItem
                {
                    Order = 0, Type = PlaylistItemType.Song, SongId = song.Id,
                    Caption = $"{SongTitle} — Carl Boberg",
                },
                new PlaylistItem
                {
                    Order = 1, Type = PlaylistItemType.BiblePassage, Caption = "Juan 3:16-18 (RV1909)",
                    BibleVersionId = bible.Id, BookNumber = 43, Chapter = 3, VerseStart = 16, VerseEnd = 18,
                },
                new PlaylistItem { Order = 2, Type = PlaylistItemType.Media, Caption = "Olas", MediaId = media.Id },
                // A presentation is the name of its tab and its first page: the
                // list only needs the entry, so no pages are made up.
                new PlaylistItem
                {
                    Order = 3, Type = PlaylistItemType.Presentation, MediaId = media.Id,
                    Caption = "Anuncios de la semana, con un nombre largo que no entra",
                },
            ],
        });
        playlists.Save(new Playlist { Name = EmptyPlaylistName });
    }

    // ── La barra de medios y la música (tanda 21b) ─────────────────

    /// <summary>The tab with the backgrounds: three videos.</summary>
    public const string BackgroundsTab = "Fondos";

    /// <summary>The tab marked «everything goes on top», with one video.</summary>
    public const string OnTopTab = "Anuncios";

    /// <summary>A tab with nothing in it (one of the three every library starts with).</summary>
    public const string EmptyMediaTab = "YouTube";

    /// <summary>The three audios of the Music tab; the second is the one loaded.</summary>
    public static readonly IReadOnlyList<string> AudioNames = ["Pad en Re", "Preludio de piano", "Música de ofrenda"];

    /// <summary>The time of the loaded audio, under its name.</summary>
    public const string AudioTime = "1:12 / 4:05";

    /// <summary>
    /// Two more backgrounds beside «Olas», a video in the announcements tab
    /// (marked to go on top of everything, as Configurar… leaves it) and three
    /// audios. The videos are copies of the bench's; the audios are only rows:
    /// nothing plays, so their files are never read (tests/medios has no audio).
    /// </summary>
    private void FillMediaBar(MediaRepository media)
    {
        foreach (var (name, tab) in new[] { ("Montañas", BackgroundsTab), ("Atardecer", BackgroundsTab), ("Bienvenida", OnTopTab) })
        {
            var copy = Path.Combine(_folder, name + ".mp4");
            File.Copy(Path.Combine(TestMediaFolder(), "prueba-3s.mp4"), copy);
            media.Add(new MediaItem { Name = name, Path = copy, Type = MediaType.Video, Category = tab });
        }

        Settings.Set($"media.tab.{OnTopTab.ToLowerInvariant()}.rule",
            new MediaTabRule(MediaTabMode.Foreground, LogoAtEnd: false).ToSetting());

        var audios = new AudioRepository(Database);
        foreach (var name in AudioNames)
            audios.Add(new EcclesiaCast.Core.Audio.AudioTrack { Name = name, Path = Path.Combine(_folder, name + ".mp3") });
    }

    /// <summary>
    /// The backgrounds tab with «Olas» alone on the output (the words cleared,
    /// so the bar and its card are the ones on the air, and its controls under
    /// the cards show) and the other two picked. The output is said to be on
    /// by hand, as PlayVideo does: no window is opened.
    /// </summary>
    public static void OpenMediaBar(MainViewModel vm)
    {
        vm.SelectedMediaTab = BackgroundsTab;
        vm.IsProjecting = true;
        vm.ToggleClearCommand.Execute(null);
        vm.ApplyBackgroundCommand.Execute(vm.MediaItems.Single(m => m.Name == "Olas"));
        vm.SelectMediaIn(vm.MediaItems.Where(m => m.Name != "Olas"), additive: false);
    }

    /// <summary>
    /// Batch 28j: the same bar with the media of «Fondos» at −40, so «Brillo»
    /// under the cards shows its number (it is kept in the rule of the tab).
    /// </summary>
    public static void DarkenMediaBar(MainViewModel vm)
    {
        OpenMediaBar(vm);
        vm.BackgroundBrightness = -40;
    }

    /// <summary>A tab without media.</summary>
    public static void OpenEmptyMediaTab(MainViewModel vm) => vm.SelectedMediaTab = EmptyMediaTab;

    /// <summary>The second audio chosen and loaded in the player, paused at 1:12.</summary>
    public static void LoadAudio(MainViewModel vm)
    {
        var track = vm.AudioTracks[1];
        vm.SelectedAudio = track;
        vm.CurrentAudio = track;
        vm.AudioDurationSeconds = 245;
        vm.AudioPositionSeconds = 72;
        vm.AudioTimeText = AudioTime;
    }

    // ── Las herramientas de texto (tanda 21c) ──────────────────────

    /// <summary>The two name plates kept in the list.</summary>
    public static readonly IReadOnlyList<NamePlate> Plates =
    [
        new NamePlate("Pastor Juan Pérez", "Predicación"),
        new NamePlate("María González", "Alabanza"),
    ];

    /// <summary>The parts of the meeting: three sections.</summary>
    public static readonly IReadOnlyList<MeetingSection> Sections =
    [
        new MeetingSection("Alabanza", 25),
        new MeetingSection("Anuncios", 5),
        new MeetingSection("Prédica", 40),
    ];

    /// <summary>The clocks of the picture: written by hand, so both benches say the same.</summary>
    public const string SectionTime = "3:42";

    public const string StopwatchTime = "28:17";

    private void FillTextTools()
    {
        Settings.Set(NamePlateList.SettingKey, NamePlateList.ToSetting(Plates));
        Settings.Set("times.sections", MeetingPlan.Serialize(Sections));
    }

    /// <summary>A notice written in «Texto rápido».</summary>
    public static void WriteQuickText(MainViewModel vm) =>
        vm.QuickText = "Reunión de oración\nmiércoles a las 20";

    /// <summary>An announcement on the screen, so «Mostrar» is lit.</summary>
    public static void ShowFootNotice(MainViewModel vm)
    {
        vm.OverlayText = "El auto ABC 123 está con las luces prendidas";
        vm.ShowOverlayCommand.Execute(null);
    }

    /// <summary>A name written in the two lines of «Placas», ready to show.</summary>
    public static void WritePlate(MainViewModel vm)
    {
        vm.NamePlateName = "Ana Ruiz";
        vm.NamePlateRole = "Anuncios";
    }

    /// <summary>Two words to paint over what is projected.</summary>
    public static void WriteHighlight(MainViewModel vm) => vm.HighlightText = "Dios; cielos";

    /// <summary>Notes on the stage screen, so their «Mostrar» is lit.</summary>
    public static void ShowNotes(MainViewModel vm)
    {
        vm.StageNotesText = "Cantamos el coro dos veces\nDespués, la ofrenda";
        vm.ShowStageNotesCommand.Execute(null);
    }

    /// <summary>The first section counting and the stopwatch of the service too.</summary>
    public static void RunTimes(MainViewModel vm)
    {
        vm.IsSectionRunning = true;
        vm.SectionClockText = SectionTime;
        vm.IsStopwatchRunning = true;
        vm.StopwatchText = StopwatchTime;
    }

    private static string TestMediaFolder()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "EcclesiaCast.slnx")))
                return Path.Combine(folder.FullName, "tests", "medios");
        }

        throw new DirectoryNotFoundException("EcclesiaCast.slnx was not found above " + AppContext.BaseDirectory);
    }

    /// <summary>The folders the program had set before the sample (none in a test that never set them).</summary>
    private static IPlatformPaths? PathsBefore()
    {
        try
        {
            return PlatformServices.Paths;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    public string Database { get; }

    /// <summary>The window of «Anuncio con QR…»: cancelled unless a test puts its own.</summary>
    public IQrAnnouncementDialog QrDialog { get; set; } = Nothing.Of<IQrAnnouncementDialog>();

    /// <summary>«Propiedades…» of a media: cancelled unless a test puts its own.</summary>
    public IMediaInspector MediaInspector { get; set; } = Nothing.Of<IMediaInspector>();

    public ISettingsStore Settings { get; }

    public ISongRepository Songs { get; }

    public IThemeRepository Themes { get; }

    /// <summary>What the main window remembers, over the sample library.</summary>
    public MainWindowSettings WindowSettings => new(Settings);

    /// <summary>
    /// Turns on a function that is hidden behind its file in the data folder
    /// (<c>HiddenFeatures</c>, «Seguir la canción»), as a tester would. Before
    /// <see cref="Build"/>: the program looks once, when it starts.
    /// </summary>
    public void TurnOn(string hiddenFeature)
    {
        var data = new SamplePaths(_folder).DataFolder;
        Directory.CreateDirectory(data);
        File.WriteAllText(Path.Combine(data, hiddenFeature + ".txt"), string.Empty);
    }

    /// <summary>
    /// The program with <see cref="SongTitle"/> open and its first slide on
    /// the output. <paramref name="split"/> leaves LIVE and PREVIEW as two
    /// boxes (Ver → «LIVE y PREVIEW separados»), as the operator would;
    /// <paramref name="keyboard"/> says which keys are held (none by default).
    /// </summary>
    public MainViewModel Build(bool split = false, IKeyboardState? keyboard = null, IPlatformInfo? platform = null)
    {
        if (split)
            WindowSettings.WriteFlag(MainWindowSettings.OutputSplitKey, true);

        var paths = new SamplePaths(_folder);
        PlatformServices.Paths = paths;
        PlatformServices.Video = Nothing.Of<IVideoEngine>();

        var presentation = new PresentationService();
        var prompt = Nothing.Of<ITextPrompt>();
        var timers = new HandTimers();
        var dispatcher = new InlineDispatcher();

        var vm = new MainViewModel(
            displayProvider: new TwoScreens(),
            projection: Nothing.Of<IProjectionWindowService>(),
            settings: Settings,
            presentation: presentation,
            songs: Songs,
            songEditor: Nothing.Of<ISongEditor>(),
            bibles: new BibleRepository(Database),
            bibleImportDialog: Nothing.Of<IBibleImportDialog>(),
            textPrompt: prompt,
            songSaver: new SongSaver(Songs, prompt),
            themes: Themes,
            themeManager: Nothing.Of<IThemeManagerDialog>(),
            songDesigner: Nothing.Of<ISongDesigner>(),
            quickTextEditor: Nothing.Of<IQuickTextEditor>(),
            media: new MediaRepository(Database),
            mediaInspector: MediaInspector,
            playlists: new PlaylistRepository(Database),
            youTube: Nothing.Of<IYouTubeBrowser>(),
            logos: new LogoRepository(Database),
            logoManager: Nothing.Of<ILogoManagerDialog>(),
            songImport: Nothing.Of<ISongImportDialog>(),
            webSongSearch: Nothing.Of<IWebSongSearchDialog>(),
            stage: Nothing.Of<IStageWindowService>(),
            stageDesigner: Nothing.Of<IStageDesigner>(),
            backup: Nothing.Of<IBackupDialog>(),
            countdownDialog: Nothing.Of<ICountdownDialog>(),
            globalSearch: Nothing.Of<IGlobalSearchDialog>(),
            audios: new AudioRepository(Database),
            audioPlayer: Nothing.Of<IAudioPlayer>(),
            updates: Nothing.Of<IUpdates>(),
            projectionViewModel: new ProjectionViewModel(presentation, new MeetingClocks()),
            dispatcher: dispatcher,
            fonts: new OneFont(),
            timers: timers,
            dialogs: Nothing.Of<IDialogs>(),
            paths: paths,
            images: new NoImages(),
            thumbnails: Nothing.Of<IThumbnailer>(),
            video: Nothing.Of<IVideoEngine>(),
            lightCopy: Nothing.Of<ILightCopyDialog>(),
            installer: Nothing.Of<IInstallerSettings>(),
            operatorScreen: Nothing.Of<IOperatorScreen>(),
            broadcastDialog: Nothing.Of<IBroadcastDialog>(),
            remoteDialog: Nothing.Of<IRemoteControlDialog>(),
            trashDialog: Nothing.Of<ITrashDialog>(),
            webEngine: Nothing.Of<IWebEngine>(),
            youTubeDownload: Nothing.Of<IYouTubeDownloadDialog>(),
            shell: Nothing.Of<IShell>(),
            newWindowCapture: Nothing.Of<IWindowCapture>,
            windowPicker: Nothing.Of<IWindowPickerDialog>(),
            newListener: Nothing.Of<ISongListener>,
            soundInput: Nothing.Of<ISoundInput>(),
            speechEar: Nothing.Of<ISpeechEar>(),
            biblePackageDialog: Nothing.Of<IBiblePackageDialog>(),
            keyboard: keyboard ?? new NoKeys(),
            listFilter: new UnfilteredLists(),
            textMeasurer: new FitsInOneSlide(),
            bibleFormatHelp: Nothing.Of<IBibleFormatHelpDialog>(),
            namePlateDesigner: Nothing.Of<INamePlateDesigner>(),
            youTubeSession: Nothing.Of<IYouTubeSession>(),
            clipboardText: Nothing.Of<IClipboardText>(),
            platformInfo: platform ?? new AllFeatures(),
            qrAnnouncement: QrDialog);
        _vm = vm;

        if (_hasSongs)
        {
            vm.SelectedSong = vm.Songs.First(s => s.Title == SongTitle);
            vm.ProjectSlideCommand.Execute(vm.Slides[0]);
        }

        return vm;
    }

    /// <summary>
    /// A video on the output, as the timer would leave it: the controls under
    /// LIVE (and under PREVIEW, merged) are on show. Written by hand, nothing plays.
    /// </summary>
    public static void PlayVideo(MainViewModel vm)
    {
        vm.HasVideoPlayback = true;
        vm.IsVideoPlaying = true;
        vm.PlaybackDurationSeconds = 190;
        vm.PlaybackPositionSeconds = 42;
        vm.PlaybackTimeText = VideoTime;
        vm.OutputVolume = 80;
    }

    // ── La Biblia (tanda 21a): lo mismo en los dos bancos ─────────

    /// <summary>The Bible tab with the books as a list, Juan and its chapter 3 chosen.</summary>
    public static void OpenBibleList(MainViewModel vm)
    {
        vm.ShowBibleTabCommand.Execute(null);
        vm.IsBibleSection = false;
        ChooseJohnThree(vm);
    }

    /// <summary>
    /// The Bible in its own section (on by default): the chapter in the middle
    /// as text to read, one row a verse, the library column wide.
    /// </summary>
    public static void OpenBibleReading(MainViewModel vm)
    {
        vm.ShowBibleTabCommand.Execute(null);
        vm.IsBibleSection = true;
        ChooseJohnThree(vm);
    }

    /// <summary>The «Sermones» tab of the library, with its two sermons and the first one chosen.</summary>
    public static void OpenSermons(MainViewModel vm)
    {
        vm.ChooseSermonsTabCommand.Execute(null);
        vm.SelectedSong = vm.Songs.First();
    }

    /// <summary>The same with the books as coloured tiles and the chapters open.</summary>
    public static void OpenBibleGrid(MainViewModel vm)
    {
        vm.ShowBibleTabCommand.Execute(null);
        if (!vm.IsBibleGridView)
            vm.ToggleBibleViewCommand.Execute(null);
        vm.BibleChaptersOpen = true;
        ChooseJohnThree(vm);
    }

    /// <summary>A search by text with two verses found.</summary>
    public static void SearchBible(MainViewModel vm)
    {
        vm.ShowBibleTabCommand.Execute(null);
        vm.IsBibleSection = false;
        vm.BibleQuery = BibleWords;
    }

    /// <summary>The versions opened, one row each, with both active.</summary>
    public static void OpenBibleVersions(MainViewModel vm)
    {
        vm.ShowBibleTabCommand.Execute(null);
        vm.IsBibleSection = false;
        vm.IsBibleVersionsExpanded = true;
        foreach (var option in vm.BibleVersionOptions)
            option.IsSelected = true;
    }

    /// <summary>Juan 3 in the first version: the chapter the pictures and the tests show.</summary>
    public static void ChooseJohnThree(MainViewModel vm)
    {
        vm.SelectedBibleBook = vm.BibleBooksAvailable.First(b => b.Number == 43);
        vm.SelectChapterCommand.Execute(vm.BibleChapters.First(c => c.Number == 3));
    }

    public void Dispose()
    {
        _vm?.StopRemote();
        _vm?.LetGo();
        if (_pathsBefore is not null)
            PlatformServices.Paths = _pathsBefore;
        PlatformServices.Video = _videoBefore;
        SqliteConnection.ClearAllPools();
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // A temporary folder left behind is not worth failing a picture.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static Song Song(string title, string artist, params (string Label, string Text)[] sections)
    {
        var song = new Song { Title = title, Artist = artist };
        foreach (var (label, text) in sections)
            song.Sections.Add(new SongSection { Label = label, Text = text });
        return song;
    }

    // ── Made-up platform services ────────────────────────────────

    /// <summary>The computer and a projector, like a church.</summary>
    private sealed class TwoScreens : IDisplayProvider
    {
        public IReadOnlyList<DisplayInfo> GetDisplays() =>
        [
            new DisplayInfo("Pantalla integrada", 0, 0, 1920, 1080, IsPrimary: true),
            new DisplayInfo("Proyector", 1920, 0, 1920, 1080, IsPrimary: false),
        ];
    }

    /// <summary>Runs at once, on the calling thread: no queue is ever left waiting.</summary>
    private sealed class InlineDispatcher : IUiDispatcher
    {
        public bool CheckAccess() => true;

        public void Post(Action action) => action();

        public void Post(Action action, UiPriority priority) => action();

        public Task InvokeAsync(Action action)
        {
            action();
            return Task.CompletedTask;
        }

        public Task<T> InvokeAsync<T>(Func<T> function) => Task.FromResult(function());
    }

    /// <summary>Timers that never tick by themselves.</summary>
    private sealed class HandTimers : IUiTimerFactory
    {
        public IUiTimer Create(TimeSpan interval) => new HandTimer { Interval = interval };

        private sealed class HandTimer : IUiTimer
        {
            public TimeSpan Interval { get; set; }

            public bool IsEnabled { get; private set; }

            public event EventHandler? Tick
            {
                add { }
                remove { }
            }

            public void Start() => IsEnabled = true;

            public void Stop() => IsEnabled = false;
        }
    }

    private sealed class SamplePaths(string root) : IPlatformPaths
    {
        public string DataFolder => Path.Combine(root, "datos");
        public string DownloadsFolder => Path.Combine(root, "videos");
        public string MusicFolder => Path.Combine(root, "musica");
        public string AudioCacheFolder => Path.Combine(root, "cache");
        public string ToolsFolder => Path.Combine(root, "tools");
        public string ModelsFolder => Path.Combine(root, "modelos");
        public string LightCopiesFolder => Path.Combine(root, "copias");
        public string BundledFolder => Path.Combine(root, "incluido");
        public string SoftouchFolder => Path.Combine(root, "Softouch");
        public IReadOnlyList<string> DocumentFolders => [Path.Combine(root, "Documents")];
    }

    private sealed class NoImages : IImageFactory
    {
        public object? FromFile(string path, int? decodeWidth = null) => null;

        public object? FromBytes(byte[] bytes, int? decodeWidth = null) => null;

        public (int Width, int Height)? ReadSize(byte[] bytes) => null;
    }

    private sealed class OneFont : IFontCatalog
    {
        public IReadOnlyList<string> InstalledFamilies() => ["Arial"];
    }

    private sealed class FitsInOneSlide : ITextMeasurer
    {
        public IReadOnlyList<(string Main, string? Secondary)> SplitToFit(
            SlideContent slide, Func<string, string>? label = null, Func<string, string>? secondaryLabel = null,
            int maxParts = 6, SlideCanvas? canvas = null) =>
            [(label?.Invoke(slide.MainText) ?? slide.MainText,
                slide.SecondaryText is null ? null : secondaryLabel?.Invoke(slide.SecondaryText) ?? slide.SecondaryText)];
    }

    /// <summary>Everything is there, as in Windows: both pictures show the same rows.</summary>
    private sealed class AllFeatures : IPlatformInfo
    {
        public PlatformSystem System => PlatformSystem.Windows;

        public bool IsAvailable(Feature feature) => true;
    }

    private sealed class NoKeys : IKeyboardState
    {
        public bool IsControlDown => false;
    }

    private sealed class UnfilteredLists : IListFilter
    {
        public void Apply<T>(System.Collections.ObjectModel.ObservableCollection<T> list, Func<T, bool>? filter)
        {
        }
    }

    /// <summary>
    /// An object that implements any interface by answering «nothing»: empty
    /// text, empty lists, completed tasks, zero, null. For the services the
    /// sample holds but never uses.
    /// </summary>
    public class Nothing : DispatchProxy
    {
        public static T Of<T>() where T : class => Create<T, Nothing>();

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
            Answer(targetMethod!.ReturnType);

        private static object? Answer(Type type)
        {
            if (type == typeof(void))
                return null;
            if (type == typeof(string))
                return string.Empty;
            if (type == typeof(Task))
                return Task.CompletedTask;
            if (type.IsArray)
                return Array.CreateInstance(type.GetElementType()!, 0);
            if (type.IsGenericType)
            {
                var definition = type.GetGenericTypeDefinition();
                var argument = type.GetGenericArguments()[0];
                if (definition == typeof(Task<>))
                {
                    return typeof(Task).GetMethod(nameof(Task.FromResult))!
                        .MakeGenericMethod(argument).Invoke(null, [Answer(argument)]);
                }

                if (definition == typeof(IReadOnlyList<>) || definition == typeof(IEnumerable<>)
                    || definition == typeof(IReadOnlyCollection<>) || definition == typeof(IList<>)
                    || definition == typeof(ICollection<>))
                    return Array.CreateInstance(argument, 0);
            }

            return type.IsValueType ? Activator.CreateInstance(type) : null;
        }
    }
}
