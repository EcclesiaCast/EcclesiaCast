using System.Diagnostics;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Media;
using MediaType = EcclesiaCast.Core.Media.MediaType;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Stage;
using EcclesiaCast.Core.Timing;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The output and the stage windows with their services, drawn in memory by
/// Avalonia.Headless (nothing opens on the screen): the size on a Retina
/// screen, the system kept awake while projecting, and what happens when the
/// screen of the output is unplugged and plugged in again.
/// </summary>
public sealed class OutputWindowTests
{
    private static readonly DisplayInfo Mac = new("Pantalla integrada", 0, 0, 2880, 1800, IsPrimary: true, Scale: 2);
    private static readonly DisplayInfo Projector = new("Proyector", 2880, 0, 1920, 1080, IsPrimary: false);

    [AvaloniaFact]
    public void The_output_covers_its_screen_in_points_and_keeps_the_system_awake()
    {
        var world = new World(Mac, Projector);

        world.Output.EnsureVisible(Mac);

        var window = world.Output.Window!;
        Assert.True(world.Output.IsOutputVisible);
        Assert.Equal(1440, window.Width);
        Assert.Equal(900, window.Height);
        Assert.False(window.ShowActivated);
        Assert.Equal(1, world.Power.On);

        world.Output.HideOutput();

        Assert.False(world.Output.IsOutputVisible);
        Assert.Equal(1, world.Power.Off);
    }

    [AvaloniaFact]
    public void Unplugging_the_projector_switches_the_output_off_and_says_so()
    {
        var world = new World(Mac, Projector);
        var lost = new List<string>();
        var changes = 0;
        world.Output.OutputScreenLost += (_, name) => lost.Add(name);
        world.Output.VisibilityChanged += (_, _) => changes++;

        world.Output.EnsureVisible(Projector);
        changes = 0;

        world.Screens.Set(Mac);
        Dispatcher.UIThread.RunJobs();

        Assert.False(world.Output.IsOutputVisible);
        Assert.Equal(["Proyector"], lost);
        Assert.True(changes > 0, "El programa no se enteró de que la salida se apagó.");
        Assert.Equal(1, world.Power.Off);

        // Plugged in again: projecting works as always.
        world.Screens.Set(Mac, Projector);
        world.Output.EnsureVisible(Projector);

        Assert.True(world.Output.IsOutputVisible);
        Assert.Equal(2, world.Power.On);
    }

    [AvaloniaFact]
    public void Another_screen_coming_and_going_leaves_the_output_alone()
    {
        var world = new World(Mac, Projector);
        var lost = 0;
        world.Output.OutputScreenLost += (_, _) => lost++;
        world.Output.EnsureVisible(Projector);

        world.Screens.Set(Mac, Projector, new DisplayInfo("Monitor del escenario", 4800, 0, 1280, 720, false));
        world.Screens.Set(Projector);

        Assert.True(world.Output.IsOutputVisible);
        Assert.Equal(0, lost);
    }

    [AvaloniaFact]
    public void The_projector_back_in_another_mode_takes_the_window_with_it()
    {
        var world = new World(Mac, Projector);
        world.Output.EnsureVisible(Projector);

        world.Screens.Set(Mac, Projector with { Width = 1280, Height = 720 });

        Assert.True(world.Output.IsOutputVisible);
        Assert.Equal(1280, world.Output.Window!.Width);
        Assert.Equal(720, world.Output.Window.Height);
    }

    [AvaloniaFact]
    public void Unplugging_the_stage_screen_switches_the_stage_off_and_says_so()
    {
        var world = new World(Mac, Projector);
        var lost = new List<string>();
        world.Stage.StageScreenLost += (_, name) => lost.Add(name);

        world.Stage.ShowOn(Projector, StageLayoutStore.Defaults()[0]);
        Assert.True(world.Stage.IsVisible);

        world.Screens.Set(Mac);

        Assert.False(world.Stage.IsVisible);
        Assert.Equal(["Proyector"], lost);
    }

    [AvaloniaFact]
    public void The_stage_window_draws_every_box_of_its_layout()
    {
        var world = new World(Mac, Projector);
        foreach (var layout in StageLayoutStore.Defaults())
        {
            world.Stage.ShowOn(Projector, layout);

            Assert.True(world.Stage.IsVisible);
            Assert.Equal(layout.Boxes.Count, world.Stage.Window!.View.Boxes.Count);
        }
    }

    /// <summary>
    /// The plate with a short video beside the words, with LibVLC for real: it
    /// plays on its own player, over and over, and leaves the background's
    /// alone. Where LibVLC cannot be loaded the test is skipped.
    /// </summary>
    [AvaloniaFact]
    public void A_name_plate_with_a_video_plays_it_and_lets_it_go_without_touching_the_background()
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina: la prueba del video de la placa no corre acá.");
            return;
        }

        var before = PlatformServices.Video;
        PlatformServices.Video = new VideoEngine(engine);
        var world = new World(Mac, Projector);
        try
        {
            world.Output.EnsureVisible(Projector);
            var projected = world.Output.Window!.Projected;
            var slide = projected.SlideView;
            world.Presentation.SetBackground(new MediaItem
            {
                Id = 7, Name = "fondo", Type = MediaType.Video, Path = VideoEngineForTests.TestVideo, Muted = true,
            });
            var background = projected.Video!;
            WaitFor(() => background.FramesDrawn > 0);

            world.Presentation.ShowNamePlate(new NamePlate("Ana Ruiz", "Anuncios", VideoEngineForTests.TestVideo));
            Dispatcher.UIThread.RunJobs();
            var video = slide.PlatePlayer!;
            var image = slide.GetVisualDescendants().OfType<Image>().Single(i => i.Name == "NamePlateImage");
            WaitFor(() => video.FramesDrawn > 2);

            Assert.NotSame(background, video);
            Assert.NotNull(image.Source);
            Assert.True(slide.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "NamePlateMediaBox").IsVisible);

            // Off and on again: it waits with the background, and goes on.
            world.Output.HideOutput();
            WaitFor(() => !video.State.IsPlaying);
            world.Output.EnsureVisible(Projector);
            WaitFor(() => video.State.IsPlaying);

            var backgroundFrames = background.FramesDrawn;
            world.Presentation.HideNamePlate();
            Dispatcher.UIThread.RunJobs();
            WaitFor(() => slide.NamePlate is null && image.Source is null && !video.State.IsPlaying);
            WaitFor(() => background.FramesDrawn > backgroundFrames + 2);
            Assert.True(background.State.IsPlaying);

            // Put up again, it plays again.
            Assert.Null(slide.PlatePlayer);
            world.Presentation.ShowNamePlate(new NamePlate("Juan Pérez", "Pastor", VideoEngineForTests.TestVideo));
            Dispatcher.UIThread.RunJobs();
            video = slide.PlatePlayer!;
            WaitFor(() => video.State.IsPlaying && image.Source is not null);

            // A plate without picture takes the video away.
            world.Presentation.ShowNamePlate(new NamePlate("Sin imagen"));
            Dispatcher.UIThread.RunJobs();
            Assert.Null(image.Source);
            WaitFor(() => !video.State.IsPlaying);
        }
        finally
        {
            world.Output.Window?.Close();
            Dispatcher.UIThread.RunJobs();
            PlatformServices.Video = before;
        }
    }

    /// <summary>The designer's preview and the multiview are windows that close.</summary>
    [AvaloniaFact]
    public void Closing_a_window_that_shows_a_video_plate_lets_its_player_go()
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina: la prueba del video de la placa no corre acá.");
            return;
        }

        var before = PlatformServices.Video;
        PlatformServices.Video = new VideoEngine(engine);
        try
        {
            var slide = new SlideView { AnimateTransitions = false };
            var window = new Window { Width = 640, Height = 360, Content = slide };
            window.Show();
            slide.NamePlate = new NamePlate("Ana Ruiz", "Anuncios", VideoEngineForTests.TestVideo);
            Dispatcher.UIThread.RunJobs();
            var video = slide.PlatePlayer!;
            WaitFor(() => video.State.IsPlaying);

            window.Close();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(PlaybackState.None, video.State);
        }
        finally
        {
            PlatformServices.Video = before;
        }
    }

    /// <summary>
    /// The projector and LIVE show the same plate: one player for both, paused
    /// only when neither is seen and closed with the last one.
    /// </summary>
    [AvaloniaFact]
    public void Every_view_of_a_video_plate_shares_one_player()
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina: la prueba del video de la placa no corre acá.");
            return;
        }

        var before = PlatformServices.Video;
        PlatformServices.Video = new VideoEngine(engine);
        var plate = new NamePlate("Ana Ruiz", "Anuncios", VideoEngineForTests.TestVideo);
        var output = new SlideView { AnimateTransitions = false };
        var live = new SlideView { AnimateTransitions = false };
        var first = new Window { Width = 640, Height = 360, Content = output };
        var second = new Window { Width = 640, Height = 360, Content = live };
        try
        {
            first.Show();
            second.Show();
            output.NamePlate = plate;
            var video = output.PlatePlayer!;
            WaitFor(() => video.FramesDrawn > 0);

            // The one that comes later has the picture at once.
            live.NamePlate = plate;
            Assert.Same(video, live.PlatePlayer);
            Assert.NotNull(PlateImage(live).Source);
            Assert.Same(PlateImage(output).Source, PlateImage(live).Source);

            // The output is switched off: LIVE goes on, as in WPF.
            output.PausePlateVideo(true);
            var frames = video.FramesDrawn;
            WaitFor(() => video.FramesDrawn > frames + 2);

            live.PausePlateVideo(true);
            WaitFor(() => !video.State.IsPlaying);
            output.PausePlateVideo(false);
            WaitFor(() => video.State.IsPlaying);

            output.NamePlate = null;
            Assert.Null(PlateImage(output).Source);
            Assert.True(video.State.HasVideo);
            second.Close();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(PlaybackState.None, video.State);
        }
        finally
        {
            first.Close();
            second.Close();
            PlatformServices.Video = before;
        }
    }

    /// <summary>Plates changed in a hurry, a file that is no video, one that is gone, a view in no window.</summary>
    [AvaloniaFact]
    public void Quick_changes_and_broken_files_of_a_video_plate_leave_nothing_behind()
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina: la prueba del video de la placa no corre acá.");
            return;
        }

        var before = PlatformServices.Video;
        PlatformServices.Video = new VideoEngine(engine);
        var folder = Directory.CreateTempSubdirectory("ecclesiacast-placa-");
        var other = Path.Combine(folder.FullName, "otro.mp4");
        var broken = Path.Combine(folder.FullName, "roto.mp4");
        File.Copy(VideoEngineForTests.TestVideo, other);
        File.WriteAllText(broken, "esto no es un video");
        var slide = new SlideView { AnimateTransitions = false };
        try
        {
            // Not in a window yet: nothing plays until it is.
            slide.NamePlate = new NamePlate("Ana", "", other);
            Assert.Null(slide.PlatePlayer);

            var window = new Window { Width = 640, Height = 360, Content = slide };
            window.Show();
            var players = new List<VlcVideoSurface> { slide.PlatePlayer! };
            for (var i = 0; i < 6; i++)
            {
                slide.NamePlate = new NamePlate("Ana", "", i % 2 == 0 ? VideoEngineForTests.TestVideo : other);
                players.Add(slide.PlatePlayer!);
                if (i % 3 == 0)
                    Dispatcher.UIThread.RunJobs();
            }

            WaitFor(() => players[^1].FramesDrawn > 2 && PlateImage(slide).Source is not null);
            Assert.All(players.SkipLast(1), p => Assert.Equal(PlaybackState.None, p.State));

            // Broken: the box is empty, as in WPF, and the next one plays.
            slide.NamePlate = new NamePlate("Ana", "", broken);
            WaitForAWhile(TimeSpan.FromMilliseconds(300));
            Assert.Null(PlateImage(slide).Source);

            slide.NamePlate = new NamePlate("Ana", "", Path.Combine(folder.FullName, "no está.mp4"));
            Assert.Null(slide.PlatePlayer);
            Assert.False(slide.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "NamePlateMediaBox").IsVisible);

            slide.NamePlate = new NamePlate("Ana", "", other);
            var last = slide.PlatePlayer!;
            WaitFor(() => last.FramesDrawn > 2);
            window.Close();
            Dispatcher.UIThread.RunJobs();
            Assert.Null(slide.PlatePlayer);
            Assert.Equal(PlaybackState.None, last.State);
        }
        finally
        {
            PlatformServices.Video = before;
            folder.Delete(recursive: true);
        }
    }

    private static Image PlateImage(SlideView slide) =>
        slide.GetVisualDescendants().OfType<Image>().Single(i => i.Name == "NamePlateImage");

    private static void WaitFor(Func<bool> done, [CallerArgumentExpression(nameof(done))] string? what = null)
    {
        var clock = Stopwatch.StartNew();
        while (!done() && clock.Elapsed < TimeSpan.FromSeconds(20))
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(5);
        }

        Assert.True(done(), $"No pasó en 20 segundos: {what}");
    }

    private static DisplayInfo InAWindow => FloatingOutput.For(FloatingOutputSettings.Current.Shape);

    /// <summary>«En una ventana» with the layout it was left in; the setting is cleared after.</summary>
    private static void WithFloatingLayout(FloatingOutput.Layout layout, Action<World, MemorySettings> test)
    {
        var settings = new MemorySettings();
        settings.Set(FloatingOutput.SettingKey, layout.ToSetting());
        FloatingOutputSettings.Load(settings);
        var world = new World(Mac, Projector);
        try
        {
            test(world, settings);
        }
        finally
        {
            world.Output.Window?.CloseForGood();
            FloatingOutputSettings.Load(new MemorySettings());
        }
    }

    [AvaloniaFact]
    public void In_a_window_the_output_is_an_ordinary_window_of_the_size_it_was_left() =>
        // A Retina screen: 640×360 pixels of the screen are 320×180 points.
        WithFloatingLayout(new FloatingOutput.Layout(OutputShape.Wide, 640, 100, 120, AlwaysOnTop: true), (world, _) =>
        {
            world.Output.EnsureVisible(InAWindow);
            var window = world.Output.Window!;
            window.SetRenderScaling(2);

            Assert.True(window.IsFloating);
            Assert.True(world.Output.IsOutputVisible);
            Assert.Equal(WindowDecorations.Full, window.WindowDecorations);
            Assert.True(window.CanResize);
            Assert.True(window.ShowInTaskbar);
            Assert.False(window.ShowActivated);
            Assert.True(window.Topmost);
            Assert.Null(window.Cursor);
            Assert.Equal(new PixelPoint(100, 120), window.Position);
            Assert.Equal(320, window.Width);
            Assert.Equal(180, window.Height);
            Assert.Equal(1, world.Power.On);

            // No screen can take it away.
            world.Screens.Set(Mac);
            Assert.True(world.Output.IsOutputVisible);
        });

    /// <summary>
    /// macOS as Avalonia tells it: every screen in points and with a scale of
    /// 1, while the window on a Retina screen has a scale of 2. It is kept in
    /// pixels, so opening it again must not make it twice as big.
    /// </summary>
    [AvaloniaFact]
    public void On_a_Retina_screen_the_window_opens_again_with_the_same_size() =>
        WithFloatingLayout(new FloatingOutput.Layout(OutputShape.Wide, 1280, 100, 120, false), (world, settings) =>
        {
            world.Screens.Set(Mac with { Width = 1440, Height = 900, Scale = 1 });
            for (var run = 0; run < 3; run++)
            {
                world.Output.EnsureVisible(InAWindow);
                var window = world.Output.Window!;
                window.SetRenderScaling(2);
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(new Size(640, 360), window.ClientSize);
                window.SaveLayout();
                Assert.Equal(1280, FloatingOutput.Layout.Parse(settings.Get(FloatingOutput.SettingKey)).PictureWidth);
                window.CloseForGood();
            }
        });

    /// <summary>Once open, moving to a screen with another scale is the system's business.</summary>
    [AvaloniaFact]
    public void A_change_of_scale_later_on_does_not_put_the_first_size_back() =>
        WithFloatingLayout(new FloatingOutput.Layout(OutputShape.Wide, 1280, 100, 120, false), (world, _) =>
        {
            world.Output.EnsureVisible(InAWindow);
            var window = world.Output.Window!;
            window.SaveLayout();
            window.Width = 800;
            window.Height = 450;
            Dispatcher.UIThread.RunJobs();

            window.SetRenderScaling(2);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(800, window.Width);
        });

    /// <summary>
    /// The least it measures is WPF's 260×180 without the border and the title
    /// bar: the small size of the menu fits whole on a notebook at 250 %.
    /// </summary>
    [AvaloniaFact]
    public void The_small_size_keeps_its_shape_at_250_percent() =>
        WithFloatingLayout(new FloatingOutput.Layout(OutputShape.Wide, 1280, 100, 120, false), (world, _) =>
        {
            world.Output.EnsureVisible(InAWindow);
            var window = world.Output.Window!;
            window.SetRenderScaling(2.5);
            window.SetPictureSize(new PictureSize(640, 360));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new Size(256, 144), window.ClientSize);
        });

    /// <summary>Another screen chosen while the window was still fading out: the old one just goes.</summary>
    [AvaloniaFact]
    public void Changing_to_a_screen_in_the_middle_of_the_fade_out_leaves_only_the_new_one() =>
        WithFloatingLayout(FloatingOutput.Layout.Default, (world, _) =>
        {
            world.Output.EnsureVisible(InAWindow);
            var floating = world.Output.Window!;
            world.Output.HideOutput();

            world.Output.EnsureVisible(Projector);
            WaitForAWhile(TimeSpan.FromSeconds(1));

            Assert.False(floating.IsVisible);
            Assert.True(world.Output.IsOutputVisible);
            Assert.False(world.Output.Window!.IsFloating);
        });

    private static void WaitForAWhile(TimeSpan time)
    {
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < time)
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(5);
        }
    }

    [AvaloniaFact]
    public void A_window_left_off_every_screen_comes_back_to_the_main_one() =>
        WithFloatingLayout(new FloatingOutput.Layout(OutputShape.Wide, 640, 9000, 9000, false), (world, _) =>
        {
            world.Output.EnsureVisible(InAWindow);

            var position = world.Output.Window!.Position;
            Assert.InRange(position.X, 0, Mac.Width);
            Assert.InRange(position.Y, 0, Mac.Height);
        });

    [AvaloniaFact]
    public void Closing_the_window_switches_the_output_off_and_it_opens_again() =>
        WithFloatingLayout(FloatingOutput.Layout.Default, (world, _) =>
        {
            var asked = 0;
            world.Output.TurnOffRequested += (_, _) =>
            {
                asked++;
                world.Output.HideOutput();
            };
            world.Output.EnsureVisible(InAWindow);
            var window = world.Output.Window!;

            window.Close();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, asked);
            Assert.False(world.Output.IsOutputVisible);
            Assert.Equal(1, world.Power.Off);

            world.Output.EnsureVisible(InAWindow);
            Assert.Same(window, world.Output.Window);
            Assert.True(world.Output.IsOutputVisible);
        });

    [AvaloniaFact]
    public void From_the_window_to_a_screen_and_back_the_output_stays_on() =>
        WithFloatingLayout(FloatingOutput.Layout.Default, (world, _) =>
        {
            world.Output.EnsureVisible(InAWindow);
            var floating = world.Output.Window!;

            world.Output.EnsureVisible(Projector);
            var full = world.Output.Window!;

            Assert.NotSame(floating, full);
            Assert.False(floating.IsVisible);
            Assert.False(full.IsFloating);
            Assert.Equal(WindowDecorations.None, full.WindowDecorations);
            Assert.True(world.Output.IsOutputVisible);
            Assert.Equal(1, world.Power.On);
            Assert.Equal(0, world.Power.Off);

            world.Output.EnsureVisible(InAWindow);
            Assert.True(world.Output.Window!.IsFloating);
        });

    [AvaloniaFact]
    public void The_menu_of_the_window_changes_shape_size_and_keeps_them() =>
        WithFloatingLayout(new FloatingOutput.Layout(OutputShape.Wide, 1280, 100, 120, false), (world, settings) =>
        {
            world.Output.EnsureVisible(InAWindow);
            var window = world.Output.Window!;
            window.SetRenderScaling(2);
            Dispatcher.UIThread.RunJobs();

            window.FillMenu();
            var headers = window.ContextMenu!.ItemsSource!.OfType<MenuItem>().Select(i => i.Header).ToList();
            Assert.Equal(8, headers.Count);
            Assert.Contains("Tamaño: 1280×720", headers);

            // The height stays (360 points), the window narrows to 4:3.
            window.ChangeShape(OutputShape.Classic);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(480, window.Width);
            Assert.Equal(360, window.Height);

            window.SetPictureSize(new PictureSize(1024, 768));
            window.SetAlwaysOnTop(true);
            Dispatcher.UIThread.RunJobs();
            window.SaveLayout();

            var kept = FloatingOutput.Layout.Parse(settings.Get(FloatingOutput.SettingKey));
            Assert.Equal(new FloatingOutput.Layout(OutputShape.Classic, 1024, 100, 120, true), kept);
        });

    /// <summary>The two services over made-up screens.</summary>
    [AvaloniaFact]
    public void A_name_plate_reaches_the_output_and_one_only_for_the_stream_does_not()
    {
        // Batch 23: the Mac's output never got the plate, so «Mostrar» of the
        // Placas tab showed nothing on the projector.
        var world = new World(Mac, Projector);
        world.Output.EnsureVisible(Projector);
        var slide = world.Output.Window!.Projected.SlideView;

        world.Presentation.ShowNamePlate(new NamePlate("Ana Ruiz", "Anuncios"));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Ana Ruiz", slide.NamePlate?.Name);

        world.Presentation.ShowNamePlate(new NamePlate("Sólo OBS", StreamOnly: true));
        Dispatcher.UIThread.RunJobs();
        Assert.Null(slide.NamePlate);

        world.Presentation.ShowNamePlate(new NamePlate("Juan Pérez"));
        world.Presentation.HideNamePlate();
        Dispatcher.UIThread.RunJobs();
        Assert.Null(slide.NamePlate);
    }

    private sealed class World
    {
        public World(params DisplayInfo[] displays)
        {
            Screens.Set(displays);
            var projection = new ProjectionViewModel(Presentation, new MeetingClocks());
            Output = new ProjectionWindowService(projection, new MacNativeOrNothing(), new FirstScreenHoldsTheOperator(), Power, Screens);
            Stage = new StageWindowService(projection, new MacNativeOrNothing(), Screens);
        }

        public PresentationService Presentation { get; } = new();

        public FakeScreens Screens { get; } = new();

        public CountingPower Power { get; } = new();

        public ProjectionWindowService Output { get; }

        public StageWindowService Stage { get; }
    }

    internal sealed class FakeScreens : IScreenList
    {
        private IReadOnlyList<DisplayInfo> _displays = [];

        public event EventHandler? Changed;

        public IReadOnlyList<DisplayInfo> GetDisplays() => _displays;

        public void Set(params DisplayInfo[] displays)
        {
            _displays = displays;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    internal sealed class CountingPower : IPowerGuard
    {
        public int On { get; private set; }

        public int Off { get; private set; }

        public void Start()
        {
        }

        public void BeginProjecting() => On++;

        public void EndProjecting() => Off++;
    }

    private sealed class FirstScreenHoldsTheOperator : IOperatorScreen
    {
        public bool Holds(DisplayInfo display) => display.IsPrimary;
    }

    /// <summary>The Mac calls: here they do nothing, on a Mac they find no real window.</summary>
    private sealed class MacNativeOrNothing : IOutputWindowNative
    {
        private readonly EcclesiaCast.Platform.Mac.MacOutputWindowNative _mac = new();

        public void Prepare(NativeWindowHandle window) => _mac.Prepare(window);

        public void Place(NativeWindowHandle window, DisplayInfo display) => _mac.Place(window, display);
    }
}
