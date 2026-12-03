using System.IO;
using System.Reflection;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Displays;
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

    /// <summary>The time of the sample video, for the controls under LIVE.</summary>
    public const string VideoTime = "0:42 / 3:10";

    private readonly string _folder;
    private readonly IPlatformPaths? _pathsBefore;
    private readonly IVideoEngine? _videoBefore;
    private MainViewModel? _vm;

    public MainWindowSamples()
    {
        var (folder, database) = DesignSamples.NewLibrary();
        _folder = folder;
        Database = database;
        Settings = new SqliteSettingsStore(database);
        Songs = new SongRepository(database);
        Themes = new ThemeRepository(database);
        ThemeSeeder.EnsureDefaults(Themes, Settings);

        Songs.Save(Song(SongTitle, "Carl Boberg",
            ("Estrofa 1", "Señor, mi Dios, al contemplar los cielos\nel firmamento y las estrellas mil"),
            ("Coro", "Mi corazón entona la canción:\n¡cuán grande es Él, cuán grande es Él!"),
            ("Estrofa 2", "Al recorrer los montes y los valles\ny ver las bellas flores al pasar")));
        Songs.Save(Song("Renuévame", "Marcos Witt",
            ("Estrofa", "Renuévame, Señor Jesús\nya no quiero ser igual")));
        Songs.Save(Song("Sublime gracia", "John Newton",
            ("Estrofa", "Sublime gracia del Señor\nque a mí, pecador, salvó")));

        _pathsBefore = PathsBefore();
        _videoBefore = PlatformServices.Video;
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

    public ISettingsStore Settings { get; }

    public ISongRepository Songs { get; }

    public IThemeRepository Themes { get; }

    /// <summary>What the main window remembers, over the sample library.</summary>
    public MainWindowSettings WindowSettings => new(Settings);

    /// <summary>
    /// The program with <see cref="SongTitle"/> open and its first slide on
    /// the output. <paramref name="split"/> leaves LIVE and PREVIEW as two
    /// boxes (Ver → «LIVE y PREVIEW separados»), as the operator would.
    /// </summary>
    public MainViewModel Build(bool split = false)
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
            mediaInspector: Nothing.Of<IMediaInspector>(),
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
            keyboard: new NoKeys(),
            listFilter: new UnfilteredLists(),
            textMeasurer: new FitsInOneSlide(),
            bibleFormatHelp: Nothing.Of<IBibleFormatHelpDialog>(),
            namePlateDesigner: Nothing.Of<INamePlateDesigner>(),
            youTubeSession: Nothing.Of<IYouTubeSession>(),
            clipboardText: Nothing.Of<IClipboardText>(),
            platformInfo: new AllFeatures());
        _vm = vm;

        vm.SelectedSong = vm.Songs.First(s => s.Title == SongTitle);
        vm.ProjectSlideCommand.Execute(vm.Slides[0]);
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

    public void Dispose()
    {
        _vm?.StopRemote();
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
            int maxParts = 6) =>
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
