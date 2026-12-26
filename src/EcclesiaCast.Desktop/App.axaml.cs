using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace EcclesiaCast.Desktop;

/// <summary>
/// Puts the program together, as <c>App.xaml.cs</c> does in WPF: the loading
/// screen first, then the library and the services (<see cref="Composition"/>),
/// then the operator's window. Closing that window quits: an output left on
/// its own is dangerous in a projection program (plan, section 13).
/// </summary>
public sealed partial class App : Application
{
    private ServiceProvider? _services;
    private ProgramRun? _run;
    private UiWatchdog? _watchdog;

    /// <summary>Another copy holds this library (Program.cs): this one only says so and ends.</summary>
    public static bool AlreadyOpen { get; set; }

    /// <summary>A test edition that cannot use its folder (Program.cs): this one only says why and ends.</summary>
    public static string? Refusal { get; set; }

    /// <summary>What the project of this system adds (Program.cs).</summary>
    public static SystemParts Parts { get; set; } = SystemParts.None;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        Controls.KeyboardContextMenu.AddShiftF10(this);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime alone && (AlreadyOpen || Refusal is not null))
        {
            // Another copy has this library and could not be brought to the
            // front, or a test edition has no folder: say so, and open nothing.
            alone.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Dispatcher.UIThread.Post(() =>
            {
                PlatformServices.Notices = new AvaloniaNotices(AvaloniaNotices.SoundFor(Parts.NoticeSound));
                if (Refusal is { } why)
                    Notice.Show(string.Format(Textos.Prueba_NoAbre, why), Textos.Prueba_Titulo, NoticeKind.Error);
                else
                    Notice.Show(SystemTexts.AlreadyOpen(CommandKey.System), "EcclesiaCast");
                alone.Shutdown();
            });
        }
        else if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            var main = Open();
            desktop.MainWindow = main;
            desktop.Exit += (_, _) => ShutDown();
            // ⌘Q and «Salir» of the Mac's Dock come as a request to end the
            // program, which would close every window without asking: they
            // close the operator's window instead, as its ✕ does. The system
            // shutting down is never held up.
            desktop.ShutdownRequested += (_, e) =>
            {
                if (main.HoldQuit(SystemEnding.Of(e)))
                    e.Cancel = true;
            };
            // A click on the icon in the Mac's Dock brings back a minimized window.
            if (TryGetFeature(typeof(IActivatableLifetime)) is IActivatableLifetime activatable)
            {
                activatable.Activated += (_, e) =>
                {
                    if (e.Kind == ActivationKind.Reopen)
                        main.ComeBackFromDock();
                };
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    private MainWindow Open()
    {
        // The loading screen goes up first. Avalonia lists the screens
        // through a window, and the view model reads them when it is made.
        var splash = new SplashWindow();
        splash.Show();

        var screens = new AvaloniaDisplayProvider(Parts.ScreenName is { } name
            ? bounds => name(bounds.X, bounds.Y, bounds.Width, bounds.Height)
            : null);
        screens.Attach(splash);
        var operatorScreen = new AvaloniaOperatorScreen();
        var notices = new AvaloniaNotices(AvaloniaNotices.SoundFor(Parts.NoticeSound));
        var video = VlcEngine.Start();

        var platform = DesktopPlatform.ForThisSystem(screens, operatorScreen, notices, video) with { Parts = Parts };
        platform.Power.Start();

        var dbPath = Composition.PrepareLibrary(platform.Paths.DataFolder, out var restored);
        _services = Composition.Build(platform, dbPath);
        // The language of the program, before any view model or window
        // writes a text (the loading screen above is still in Spanish).
        Presentation.Strings.UiLanguage.ApplyAtStart(
            _services.GetRequiredService<EcclesiaCast.Core.Abstractions.ISettingsStore>());
        Desktop.Styles.EcclesiaCastTheme.NameTextMenu(this);
        var vm = _services.GetRequiredService<MainViewModel>();
        // The stream is shown inside the window only where there is a browser.
        vm.HasBroadcastView = Parts.Web is not null;
        Composition.Start(_services);

        // This opening counted and the clock of the session started, then
        // the mark of a run in progress (fase 3, points 3 and 4).
        var run = ProgramRun.Begin(_services, platform.Paths.DataFolder);
        _run = run;

        var main = new MainWindow { DataContext = vm };
        // A test edition says so in the title, to tell it from the church's program.
        if (TestEdition.IsTest)
            main.Title = $"{main.Title} ({Textos.Prueba_Marca})";
        main.AttachLayoutPersistence(
            _services.GetRequiredService<Presentation.Services.MainWindowSettings>(),
            _services.GetRequiredService<Presentation.Services.UiModeChoice>());
        main.FitToScreen(_services.GetRequiredService<Presentation.Services.MainWindowSettings>());
        main.AttachDialogs(_services.GetRequiredService<IMainWindowDialogs>());
        main.AttachTutorialWindows(_services.GetRequiredService<TutorialWindows>().Create);
        main.AttachWebBrowser(Parts.Web);
        main.AttachNowPlaying(Parts.NowPlaying);
        screens.Attach(main);
        // On a Mac, «Acerca de», «Ajustes…» and «Salir» go in the program's
        // own menu, the first of the bar (with any window in front).
        if (main.MacMenu is { } macMenu)
            NativeMenu.SetMenu(this, macMenu.ProgramMenu);
        operatorScreen.Window = main;
        _services.GetRequiredService<AvaloniaClipboardText>().Window = main;
        _services.GetRequiredService<AvaloniaKeyboardState>().Track(main);
        var settings = _services.GetRequiredService<EcclesiaCast.Core.Abstractions.ISettingsStore>();
        var menus = _services.GetRequiredService<MenuDialogs>();
        main.Opened += (_, _) =>
        {
            splash.Close();
            // Only now is it known which screen the operator's window came back on.
            vm.OperatorPlaced();

            // With the window on screen, and after it is drawn: what opens by
            // itself waits for the operator, as WPF's ContentRendered does.
            Dispatcher.UIThread.Post(() =>
            {
                // Last, so the slow start-up is not mistaken for a freeze.
                _watchdog ??= new UiWatchdog(action => Dispatcher.UIThread.Post(action, DispatcherPriority.Normal));
                _watchdog.Start();

                if (DiskSpaceWarning.Check() is { } lowSpace)
                    Notice.Show(lowSpace, DiskSpaceWarning.Title, NoticeKind.Warning);

                // A copy made on another computer may point at pictures and
                // videos that are not here (an old copy without its files, or
                // tabs left out of it): asked first, as WPF does before its
                // window opens. The Mac's folder picker needs a window, so it
                // waits for this one; the notices of the start come only once
                // it is answered (its dialogs wait for the operator), never
                // over it (revisión de la 28o).
                if (restored && _services?.GetService<Presentation.Services.IBackupDialog>() is Presentation.Services.BackupDialog backup
                    && backup.FindMissingFiles(afterRestore: true))
                    vm.ReloadAfterRelink();

                _ = StartupNotices.ShowAsync(
                    settings,
                    () => menus.ShowAbout(firstRun: true),
                    vm.OfferInstalledBiblePackageAsync,
                    main.StartWelcomeTour,
                    () => run.Feedback.AskAfterCrash(run.LastRunCrashed));
            });

            // The quiet search of a new version (Mac, and Windows where it installs).
            _services?.GetService<ProgramUpdates>()?.StartAutomaticCheck();
        };

        // An error while the program is in use: a line in the status bar and
        // in the log, and the program goes on (as in WPF).
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            Log.Error(e.Exception, "Error sin atrapar");
            vm.StatusText = "Hubo un error; el programa sigue. Quedó anotado en el registro.";
            e.Handled = true;
        };

        Log.Information("Ventana del operador lista");
        return main;
    }

    private void ShutDown()
    {
        // First the end of the session, as WPF's OnExit: the minutes once and
        // the mark of a run in progress taken away.
        _run?.End();
        _watchdog?.Stop();

        if (_services is null)
            return;

        // A light copy being made is cut: left running, ffmpeg would outlive the program.
        LightVideoCache.Shutdown();

        // Stop listening on the network before the process goes away.
        var vm = _services.GetService<MainViewModel>();
        vm?.StopRemote();
        vm?.StopAudio();
        vm?.StopWindowCapture();
        vm?.ShutDownListening();
        _services.GetService<IPowerGuard>()?.EndProjecting();
        Parts.SoundOutputs?.Stop();
        // A PowerPoint being converted is let end, so it does not stay running.
        (PlatformServices.Decks as QueuedDecks)?.Close(TimeSpan.FromSeconds(15));
        // A new version downloaded and waiting goes in now that the program
        // closes: the helper waits for this process to end (batch 25).
        _services.GetService<MacUpdates>()?.HandOverOnExit();
        _services.Dispose();
        _services = null;
    }
}
