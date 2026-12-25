using Avalonia.Platform;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Timing;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Platform.Mac;
using EcclesiaCast.Platform.Windows;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;
using LibVLCSharp.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace EcclesiaCast.Desktop;

/// <summary>What only the system the program runs on can give.</summary>
public sealed record DesktopPlatform(
    IPlatformPaths Paths,
    IOutputWindowNative Native,
    IPowerGuard Power,
    IScreenList Screens,
    IOperatorScreen OperatorScreen,
    INotices Notices,
    LibVLC? Video)
{
    /// <summary>What the project of this system adds: the web panel's browser.</summary>
    public SystemParts Parts { get; init; } = SystemParts.None;

    /// <summary>
    /// The pieces of this system: those of a Mac (Platform.Mac), or on
    /// Windows the same folders and calls the WPF program uses (their files
    /// are shared with Platform.Windows).
    /// </summary>
    public static DesktopPlatform ForThisSystem(IScreenList screens, IOperatorScreen operatorScreen, INotices notices, LibVLC? video) =>
        OperatingSystem.IsWindows()
            ? new(SystemPaths, new WindowsOutputWindowNative(), new WindowsPowerGuard(),
                screens, operatorScreen, notices, video)
            : new(SystemPaths, new MacOutputWindowNative(), new MacPowerGuard(),
                screens, operatorScreen, notices, video);

    private static IPlatformPaths? _systemPaths;

    /// <summary>
    /// The folders of this system, read once (the log needs them before anything
    /// else), and those of the test edition where the package is one.
    /// </summary>
    public static IPlatformPaths SystemPaths => _systemPaths ??= MakeSystemPaths();

    private static IPlatformPaths MakeSystemPaths()
    {
        TestEdition.Start();
        // A test edition that cannot open has no business knowing any folder.
        if (TestEdition.Refusal is { } refusal)
            throw new InvalidOperationException(refusal);

        IPlatformPaths system = OperatingSystem.IsWindows() ? new WindowsPlatformPaths() : new MacPlatformPaths();
        return TestEdition.DataFolder is { } folder ? new TestEditionPaths(system, folder) : system;
    }
}

/// <summary>
/// The composition root of the Avalonia program: the real
/// <see cref="MainViewModel"/>, made the way <c>App.xaml.cs</c> makes it in
/// WPF, with the Avalonia platform services. The dialogs phase 3 has not made
/// yet are all served by <see cref="NotOnMacYet"/>.
/// </summary>
public static class Composition
{
    /// <summary>
    /// The library, ready to open: a restore chosen in the previous run
    /// swapped in, the database brought up to date, the trash emptied of
    /// what is older than 30 days and the themes of the first start made.
    /// Returns the path of the database.
    /// </summary>
    public static string PrepareLibrary(string dataFolder) => PrepareLibrary(dataFolder, out _);

    /// <param name="restored">True when a restore was swapped in: the missing files are asked about once the window is up.</param>
    public static string PrepareLibrary(string dataFolder, out bool restored)
    {
        Directory.CreateDirectory(dataFolder);
        var dbPath = Path.Combine(dataFolder, "ecclesiacast.db");
        // Where the pictures of the slides are, for whoever draws them.
        EcclesiaCast.Core.Presentation.SlideImages.Folder = EcclesiaCast.Core.Presentation.SlideImages.FolderFor(dbPath);

        var restore = DatabaseBackup.ApplyPendingRestore(dbPath);
        restored = restore.Restored;
        if (restore.Restored)
        {
            Log.Information("Biblioteca restaurada desde una copia de seguridad");
            Notice.Show(
                "Por las dudas, la biblioteca que tenías antes quedó guardada en:\n\n"
                + DatabaseBackup.ReplacedLibraryPath(dbPath),
                "Se restauró la copia de seguridad");
        }
        else if (restore.WasStaged)
        {
            Log.Error("No se pudo aplicar la restauración pendiente: {Error}", restore.Error);
            Notice.Show(
                "Suele ser otra ventana de EcclesiaCast abierta. Cerralas todas y volvé a abrir el "
                + "programa; la copia sigue esperando y se restaura sola.\n\n"
                + $"Detalle: {restore.Error}",
                "No se pudo restaurar la copia: algo está usando la biblioteca",
                NoticeKind.Warning);
        }

        using (var db = new AppDbContext(dbPath))
            db.Database.Migrate();

        var purgeLimit = EcclesiaCast.Core.Songs.TrashPolicy.PurgeLimit(DateTime.UtcNow);
        new SongRepository(dbPath).PurgeOlderThan(purgeLimit);
        new ThemeRepository(dbPath).PurgeOlderThan(purgeLimit);
        ThemeSeeder.EnsureDefaults(new ThemeRepository(dbPath), new SqliteSettingsStore(dbPath));
        return dbPath;
    }

    /// <summary>
    /// Sets the platform services the static helpers reach (first thing, as
    /// WPF does) and builds every service. The caller disposes it.
    /// </summary>
    public static ServiceProvider Build(DesktopPlatform platform, string dbPath)
    {
        var dispatcher = new AvaloniaUiDispatcher();
        var timers = new AvaloniaUiTimerFactory();
        var videoEngine = new VideoEngine(platform.Video);

        PlatformServices.Dispatcher = dispatcher;
        PlatformServices.Timers = timers;
        PlatformServices.Notices = platform.Notices;
        PlatformServices.Paths = platform.Paths;
        PlatformServices.IsTestEdition = TestEdition.IsTest;
        PlatformServices.Video = videoEngine;
        PlatformServices.ProgramVolume = platform.Parts.ProgramVolume;
        // The logo that comes with the program, the same picture as WPF's.
        PlatformServices.DefaultLogoPicture = () => AssetLoader.Open(
            new Uri("avares://EcclesiaCast.Desktop/Assets/logo-ecclesiacast.png"));
        // As WPF, before any player: it says when the speakers were changed.
        platform.Parts.SoundOutputs?.Start();
        // PDF pages: the reader the project of the system brings (Windows), or
        // the Mac's own. PowerPoint only where it is brought, one at a time.
        PlatformServices.Documents = platform.Parts.Documents ?? MacPdfRenderer.ForThisSystem();
        PlatformServices.Decks = platform.Parts.Decks is { } decks ? new QueuedDecks(decks) : null;
        // The stream page does not draw the ready name plate designs: it gets them as a picture.
        PlatformServices.PlateArt = Controls.NamePlateArt.SavePng;
        PlatformServices.ElementsArt = Controls.ThumbnailDecor.ElementsPng;
        // The spelling checker of the text boxes. The dictionary is opened later,
        // with the first word; the church's own words are next to the library.
        PlatformServices.Spelling = new SpellChecker(
            HunspellWords.Open, new Core.Spelling.ChurchDictionary(platform.Paths.DataFolder));

        var services = new ServiceCollection();
        services.AddSingleton<IUiDispatcher>(dispatcher);
        services.AddSingleton<IUiTimerFactory>(timers);
        services.AddSingleton(platform.Notices);
        services.AddSingleton(platform.Paths);
        services.AddSingleton<IVideoEngine>(videoEngine);
        services.AddSingleton(platform.Native);
        services.AddSingleton(platform.Power);
        services.AddSingleton(platform.Screens);
        services.AddSingleton<IDisplayProvider>(platform.Screens);
        services.AddSingleton(platform.OperatorScreen);
        services.AddSingleton<IImageFactory, AvaloniaImageFactory>();
        services.AddSingleton<IFontCatalog>(AvaloniaFontCatalog.Current);
        services.AddSingleton<AvaloniaClipboardText>();
        services.AddSingleton<IClipboardText>(sp => sp.GetRequiredService<AvaloniaClipboardText>());
        if (platform.Parts.Thumbnails is { } thumbnails)
            services.AddSingleton(_ => thumbnails(platform.Paths));
        else
            services.AddSingleton<IThumbnailer, AvaloniaThumbnailer>();
        services.AddSingleton(platform.Parts.InstallerChoices ?? new NoInstallerSettings());
        if (platform.Parts.Web is { } web)
            services.AddSingleton(web);
        Pictures.BringsRemote = platform.Parts.Web is not null;
        services.AddSingleton<IWebEngine>(new AvaloniaWebEngine(platform.Parts.Web));
        services.AddSingleton<IShell, DesktopShell>();
        services.AddSingleton<IPlatformInfo>(new AvaloniaPlatformInfo(platform.Parts));
        services.AddSingleton(_ => new AvaloniaKeyboardState());
        services.AddSingleton<IKeyboardState>(sp => sp.GetRequiredService<AvaloniaKeyboardState>());
        services.AddSingleton<AvaloniaListFilter>();
        services.AddSingleton<IListFilter>(sp => sp.GetRequiredService<AvaloniaListFilter>());
        services.AddSingleton<ITextMeasurer, AvaloniaTextMeasurer>();

        services.AddSingleton<IPresentationService, PresentationService>();
        services.AddSingleton<MeetingClocks>();
        services.AddSingleton<ProjectionViewModel>();
        services.AddSingleton<ProjectionWindowService>();
        services.AddSingleton<IProjectionWindowService>(sp => sp.GetRequiredService<ProjectionWindowService>());
        services.AddSingleton<StageWindowService>();
        services.AddSingleton<IStageWindowService>(sp => sp.GetRequiredService<StageWindowService>());

        services.AddSingleton<ISettingsStore>(_ => new SqliteSettingsStore(dbPath));
        services.AddSingleton<ISongRepository>(_ => new SongRepository(dbPath));
        services.AddSingleton<IBibleRepository>(_ => new BibleRepository(dbPath));
        services.AddSingleton<IThemeRepository>(_ => new ThemeRepository(dbPath));
        services.AddSingleton<IMediaRepository>(_ => new MediaRepository(dbPath));
        services.AddSingleton<IAudioRepository>(_ => new AudioRepository(dbPath));
        services.AddSingleton<IPlaylistRepository>(_ => new PlaylistRepository(dbPath));
        services.AddSingleton<ILogoRepository>(_ => new LogoRepository(dbPath));
        services.AddSingleton<IAudioPlayer>(_ => new VlcAudioPlayer(() => videoEngine.Instance));
        services.AddSingleton<SongSaver>();

        services.AddSingleton<IRemoteControlDialog, AvaloniaRemoteControlDialog>();
        services.AddSingleton<IDialogs, AvaloniaDialogs>();
        services.AddSingleton<MenuDialogs>();
        // Making the session counts one opening of the program: the operator's
        // window has to ask for FeedbackDialogs as it starts (batch 19).
        services.AddSingleton(sp => new FeedbackSession(
            sp.GetRequiredService<ISettingsStore>(), platform.Paths.DataFolder,
            OperatingSystem.IsMacOS() ? "Mac" : "Windows",
            readComputerLater: OperatingSystem.IsMacOS()
                ? () => MacComputerInfo.ReadAsync(sp.GetRequiredService<IScreenList>().GetDisplays())
                : null)
        {
            AsksForEmail = true,
        });
        services.AddSingleton<FeedbackDialogs>();
        // «Ajustes» and the learning or advanced layout it chooses.
        services.AddSingleton<MainWindowSettings>();
        services.AddSingleton(sp => new UiModeChoice(
            sp.GetRequiredService<MainWindowSettings>,
            advanced =>
            {
                if (Avalonia.Application.Current is { } app)
                    Styles.EcclesiaCastTheme.ShowHints(app, !advanced);
            }));
        services.AddSingleton<ListeningDialog>();
        services.AddSingleton<SettingsDialog>();
        services.AddSingleton<MultiviewDialog>();
        // What the operator's menu opens by itself (Ajustes, Pixabay, Acerca de…).
        services.AddSingleton<IMainWindowDialogs, MainWindowDialogs>();
        // The windows a tutorial opens beside its card.
        services.AddSingleton<TutorialWindows>();

        // Every other dialog: «Esto todavía no está en la versión de Mac».
        services.AddSingleton<ISongEditor, AvaloniaSongEditor>();
        services.AddSingleton<IBibleImportDialog, AvaloniaBibleImportDialog>();
        services.AddSingleton<ITextPrompt, AvaloniaTextPrompt>();
        services.AddSingleton<IThemeManagerDialog, AvaloniaThemeManagerDialog>();
        services.AddSingleton<ISongDesigner, AvaloniaSongDesigner>();
        services.AddSingleton<IQuickTextEditor, AvaloniaQuickTextEditor>();
        services.AddSingleton<IMediaInspector, AvaloniaMediaInspector>();
        if (platform.Parts.Web is not null)
            services.AddSingleton<IYouTubeBrowser, AvaloniaYouTubeBrowser>();
        else
            services.AddSingleton(_ => NotOnMacYet.For<IYouTubeBrowser>());
        services.AddSingleton<ILogoManagerDialog, AvaloniaLogoManagerDialog>();
        services.AddSingleton<ISongImportDialog, AvaloniaSongImportDialog>();
        services.AddSingleton<IWebSongSearchDialog, AvaloniaWebSongSearchDialog>();
        services.AddSingleton<IStageDesigner, AvaloniaStageDesigner>();
        services.AddSingleton<IBackupDialog>(sp => new BackupDialog(
            dbPath,
            sp.GetRequiredService<IDialogs>(),
            new AvaloniaBackupWindows(),
            Relaunch.Start,
            beQuiet: () => sp.GetRequiredService<FeedbackSession>().Quiet = true,
            shutdown: () => (Avalonia.Application.Current?.ApplicationLifetime
                as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.Shutdown()));
        services.AddSingleton<ICountdownDialog, AvaloniaCountdownDialog>();
        services.AddSingleton<ILightCopyDialog, AvaloniaLightCopyDialog>();
        services.AddSingleton<IColorPicker, AvaloniaColorPicker>();
        services.AddSingleton<IBibleFormatHelpDialog, AvaloniaBibleFormatHelpDialog>();
        services.AddSingleton<INamePlateDesigner, AvaloniaNamePlateDesigner>();
        // Its window is of the 1.7.0 and not made here yet (docs/plan-mac.md).
        services.AddSingleton(_ => NotOnMacYet.For<IQrAnnouncementDialog>());
        // Without a browser with a YouTube account (a Mac), yt-dlp goes without one.
        if (platform.Parts.Web is not null)
            services.AddSingleton<IYouTubeSession, BrowserYouTubeSession>();
        else
            services.AddSingleton<IYouTubeSession, NoYouTubeSession>();
        services.AddSingleton<IBiblePackageDialog>(_ => new BiblePackageDialog(list =>
        {
            var window = new BiblePackageWindow(list);
            Modal.Run(window);
            return window.Accepted;
        }));
        if (platform.Parts.WindowCapture is not null)
            services.AddSingleton<IWindowPickerDialog, AvaloniaWindowPickerDialog>();
        else
            services.AddSingleton(_ => NotOnMacYet.For<IWindowPickerDialog>());
        services.AddSingleton<IYouTubeDownloadDialog, AvaloniaYouTubeDownloadDialog>();
        services.AddSingleton<ITrashDialog, AvaloniaTrashDialog>();
        services.AddSingleton<IBroadcastDialog, AvaloniaBroadcastDialog>();
        services.AddSingleton<IPixabayWindow, AvaloniaPixabayWindow>();
        services.AddSingleton<IGlobalSearchDialog, AvaloniaGlobalSearchDialog>();

        // The updates: on a Mac the program updates itself (batch 25); on
        // Windows it runs the new setup.exe, where the project of the system
        // brings what starts it (a test edition does not).
        if (platform.Parts.Installer is { } installer && !OperatingSystem.IsMacOS())
        {
            services.AddSingleton(sp => new InstallerUpdates(
                sp.GetRequiredService<ISettingsStore>(),
                IsProjecting(sp),
                sp.GetRequiredService<FeedbackSession>(),
                installer,
                new EcclesiaCast.Core.Updates.WindowsSignatureReader(),
                platform.Paths.DataFolder,
                dbPath));
            services.AddSingleton<IUpdates>(sp => sp.GetRequiredService<InstallerUpdates>());
            services.AddSingleton<ProgramUpdates>(sp => sp.GetRequiredService<InstallerUpdates>());
        }
        else if (OperatingSystem.IsMacOS())
        {
            services.AddSingleton(sp => new MacUpdates(
                sp.GetRequiredService<ISettingsStore>(),
                sp.GetRequiredService<IProjectionWindowService>(),
                sp.GetRequiredService<IShell>(),
                sp.GetRequiredService<FeedbackSession>(),
                platform.Paths.DataFolder,
                dbPath));
            services.AddSingleton<IUpdates>(sp => sp.GetRequiredService<MacUpdates>());
            services.AddSingleton<ProgramUpdates>(sp => sp.GetRequiredService<MacUpdates>());
        }
        else
        {
            services.AddSingleton(_ => NotOnMacYet.Silent<IUpdates>());
        }

        // Functions the Avalonia program never offers (IPlatformInfo says
        // so): answered without a notice.
        services.AddSingleton(_ => platform.Parts.Listening?.Inputs ?? NotOnMacYet.Silent<ISoundInput>());
        services.AddSingleton(_ => platform.Parts.Listening?.Ear ?? NotOnMacYet.Silent<ISpeechEar>());
        services.AddSingleton<Func<ISongListener>>(_ => platform.Parts.Listening is { } listening
            ? () => listening.NewListener(dispatcher)
            : NotOnMacYet.Silent<ISongListener>);
        services.AddSingleton<Func<IWindowCapture>>(provider => platform.Parts.WindowCapture is { } newCapture
            ? () =>
            {
                var capture = newCapture();
                // Windows' own picker opens over the operator's window.
                capture.PickerOwner = () => Modal.Owner?.TryGetPlatformHandle()?.Handle ?? 0;
                _ = new WindowCaptureWriter(capture);
                return capture;
            }
            : NotOnMacYet.Silent<IWindowCapture>);

        services.AddSingleton<MainViewModel>();
        return services.BuildServiceProvider();
    }

    private static Func<bool> IsProjecting(IServiceProvider services)
    {
        var projection = services.GetRequiredService<IProjectionWindowService>();
        return () => projection.IsOutputVisible;
    }

    /// <summary>
    /// After the services exist: the settings the WPF start-up loads, and
    /// the operator warned when the screen of the output or the stage goes
    /// away, with the list of screens read again.
    /// </summary>
    public static void Start(IServiceProvider services)
    {
        var settings = services.GetRequiredService<ISettingsStore>();
        TransitionSettings.Load(settings);
        BroadcastStyleSettings.Load(settings);
        // 1.6.x: what goes out at the general address, the stream's transitions
        // and the sermon designs of the church's own, as in WPF.
        BroadcastTransitionSettings.Load(settings);
        GeneralOutputSettings.Load(settings);
        OwnSermonDesignSettings.Load(settings);
        // «En una ventana»: its shape and place, before the list of screens is read.
        FloatingOutputSettings.Load(settings);
        // 1.7.0: the area of an LED screen, the shape of the stream, and the
        // slide layouts and QR codes kept by the church, as in WPF.
        OutputAreaSettings.Load(settings);
        BroadcastShapeSettings.Load(settings);
        OwnSlideLayoutSettings.Load(settings);
        SavedQrSettings.Load(settings);
        services.GetRequiredService<UiModeChoice>().Restore();

        var vm = services.GetRequiredService<MainViewModel>();
        var screens = services.GetRequiredService<IScreenList>();
        var projection = services.GetRequiredService<ProjectionWindowService>();
        var stage = services.GetRequiredService<StageWindowService>();
        var dispatcher = services.GetRequiredService<IUiDispatcher>();

        var watch = new ScreenWatch(vm, screens);
        screens.Changed += (_, _) => watch.ScreensChanged();
        projection.OutputScreenLost += (_, name) => Warn(vm, dispatcher,
            $"Se desconectó la pantalla de la salida ({name}) y la salida se apagó. "
            + "Cuando la vuelvas a enchufar, prendé la salida otra vez.",
            "Se desconectó la pantalla de la salida");
        // In the status bar, with its red flash, and no notice to answer: it
        // happens in the middle of the service.
        projection.YouTubeTroubled += (_, problem) =>
        {
            vm.StatusText = problem switch
            {
                YouTubeProblem.NoBrowser => Textos.Salida_YouTube_NoAbre,
                YouTubeProblem.NoAnswer => Textos.Salida_YouTube_NoArranca,
                YouTubeProblem.BackAgain => Textos.Salida_YouTube_Vuelve,
                _ => Textos.Salida_YouTube_SeCayo,
            };
            vm.StatusAlert++;
        };
        stage.StageScreenLost += (_, name) => Warn(vm, dispatcher,
            $"Se desconectó la pantalla del escenario ({name}) y el escenario se apagó.",
            "Se desconectó la pantalla del escenario");
    }

    /// <summary>
    /// The list of screens, read again whenever one is plugged in or out.
    /// A chosen screen that went away is remembered: when it comes back it
    /// is chosen again by itself, so projecting is one click as always. If
    /// meanwhile the operator picked another, that one stays.
    /// </summary>
    internal sealed class ScreenWatch(MainViewModel vm, IScreenList screens)
    {
        private readonly Missing _output = new();
        private readonly Missing _stage = new();

        public void ScreensChanged()
        {
            var now = screens.GetDisplays();
            _output.Before(vm.SelectedDisplay, now);
            _stage.Before(vm.SelectedStageDisplay, now);

            vm.RefreshDisplaysCommand.Execute(null);

            if (_output.Back(now) is { } output && vm.Displays.FirstOrDefault(d => d.Info == output) is { } back)
                vm.SelectedDisplay = back;
            if (_stage.Back(now) is { } stage && vm.StageDisplays.FirstOrDefault(d => d.Info == stage) is { } stageBack)
                vm.SelectedStageDisplay = stageBack;

            _output.After(vm.SelectedDisplay);
            _stage.After(vm.SelectedStageDisplay);
        }

        /// <summary>
        /// The screens that went away, the one the operator chose first and then
        /// what the program had put in its place and went too.
        /// </summary>
        private sealed class Missing
        {
            private readonly List<DisplayInfo> _gone = [];
            private string? _instead;

            public void Before(DisplayOption? chosen, IReadOnlyList<DisplayInfo> now)
            {
                // The operator picked another one while it was away.
                if (chosen?.Info.DeviceName != _instead)
                    _gone.Clear();

                if (chosen is { BroadcastOnly: false, Floating: false } && DisplayMemory.Find(chosen.Info, now) is null)
                    _gone.Add(chosen.Info);
            }

            public DisplayInfo? Back(IReadOnlyList<DisplayInfo> now)
            {
                for (var i = 0; i < _gone.Count; i++)
                {
                    if (DisplayMemory.Find(_gone[i], now) is not { } back)
                        continue;
                    // Those before it are still awaited.
                    _gone.RemoveRange(i, _gone.Count - i);
                    return back;
                }

                return null;
            }

            public void After(DisplayOption? chosen) => _instead = chosen?.Info.DeviceName;
        }
    }

    private static void Warn(MainViewModel vm, IUiDispatcher dispatcher, string message, string title)
    {
        vm.StatusText = message;
        // After the screen change has been dealt with, not in the middle of it.
        dispatcher.Post(() => Notice.Show(message, title, NoticeKind.Warning));
    }
}
