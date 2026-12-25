using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.ScreenSamples;
using LibVLCSharp.Shared;
using MediaType = EcclesiaCast.Core.Media.MediaType;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The media properties of 1.7.0 (batch 28aa): «Color», «Al borde», the magnet
/// of the drag, the shape of the output and «Reproducir» with no sound.
/// </summary>
public sealed partial class MediaInspectorWindowTests
{
    private static T Named<T>(Window window, string name) where T : Control =>
        window.FindControl<T>(name) ?? throw new InvalidOperationException(name);

    private static MediaInspectorWindow Show(
        MediaItem item, FakeColorPicker? colors = null, Func<string, int>? tab = null)
    {
        var window = MediaInspectorSample.Make(item, colors ?? new FakeColorPicker(), tabBrightness: tab);
        window.Show();
        ScreenBenchTests.Settle();
        return window;
    }

    private static void Click(Window window, Control control)
    {
        control.BringIntoView();
        ScreenBenchTests.Settle();
        var at = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        ScreenBenchTests.Settle();
    }

    private static void ClickNamed(Window window, string name) => Click(window, Named<Button>(window, name));

    private static double Value(Window window, string name) => Named<NumericField>(window, name).Value;

    private static void Type(Window window, string name, double value)
    {
        Named<NumericField>(window, name).Value = value;
        ScreenBenchTests.Settle();
    }

    private static FramedMediaPreview Preview(Window window) => Named<FramedMediaPreview>(window, "Preview");

    // ── «Color» ──────────────────────────────────────────────────

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Brightness_and_tint_are_drawn_saved_and_shown_again(bool video)
    {
        var item = video ? DesignSamples.Video() : DesignSamples.Image();
        var colors = new FakeColorPicker { Answer = "#FF0000" };
        var window = Show(item, colors);
        var preview = Preview(window);

        // Nothing yet: no layer is even made.
        Assert.Equal((null, null), preview.Veils);

        Type(window, "BrightnessField", -40);
        var veil = preview.Veils.Brightness!;
        Assert.True(veil.IsVisible);
        Assert.Equal(Brushes.Black, veil.Fill);

        ClickNamed(window, "TintColorButton");
        Assert.Equal("#1E3A8A", colors.AskedWith);
        // A colour with no strength would show nothing: it takes 30.
        Assert.Equal(30, Value(window, "TintField"));
        var tint = preview.Veils.Tint!;
        Assert.True(tint.IsVisible);
        Assert.Equal(Colors.Red, ((ISolidColorBrush)tint.Fill!).Color);
        Assert.Equal(Colors.Red, ((ISolidColorBrush)Named<Border>(window, "TintSwatch").Background!).Color);
        // Nothing is written until it is saved.
        Assert.Null(item.Tint);

        ClickNamed(window, "SaveButton");
        Assert.Equal((-40d, "#FF0000", 30d), (item.Brightness, item.Tint, item.TintStrength));

        var again = Show(item, colors);
        Assert.Equal(-40, Value(again, "BrightnessField"));
        Assert.Equal(30, Value(again, "TintField"));
        Assert.True(Preview(again).Veils.Tint!.IsVisible);

        // The second time the picker opens on the tint it has.
        ClickNamed(again, "TintColorButton");
        Assert.Equal("#FF0000", colors.AskedWith);

        ClickNamed(again, "ResetColourButton");
        Assert.Equal((0d, 0d), (Value(again, "BrightnessField"), Value(again, "TintField")));
        Assert.False(Preview(again).Veils.Tint!.IsVisible);
        Assert.False(Preview(again).Veils.Brightness!.IsVisible);
        ClickNamed(again, "SaveButton");
        Assert.Equal((0d, null, 0d), (item.Brightness, item.Tint, item.TintStrength));
    }

    [AvaloniaFact]
    public void A_cancelled_picker_changes_nothing()
    {
        var item = DesignSamples.Image();
        var window = Show(item, new FakeColorPicker { Answer = null });

        ClickNamed(window, "TintColorButton");

        Assert.Equal(0, Value(window, "TintField"));
        Assert.Null(Preview(window).Veils.Tint);
        ClickNamed(window, "SaveButton");
        Assert.Null(item.Tint);
    }

    [AvaloniaFact]
    public void The_tab_says_what_it_adds_and_the_preview_adds_it()
    {
        var item = DesignSamples.Image();
        item.Category = "Fondos";
        var window = Show(item, tab: tab => tab == "Anuncios" ? -30 : tab == "Fondos" ? 20 : 0);
        var note = Named<TextBlock>(window, "TabBrightnessNote");
        var category = Named<ComboBox>(window, "CategoryBox");

        Assert.Equal("la pestaña suma +20", note.Text);
        Assert.Equal(Brushes.White, Preview(window).Veils.Brightness!.Fill);

        category.Text = "Anuncios";
        ScreenBenchTests.Settle();
        Assert.Equal("la pestaña suma −30", note.Text);
        Assert.Equal(Brushes.Black, Preview(window).Veils.Brightness!.Fill);

        // The list, not only the writing.
        category.SelectedItem = "YouTube";
        ScreenBenchTests.Settle();
        Assert.Equal(string.Empty, note.Text);
        Assert.False(Preview(window).Veils.Brightness!.IsVisible);

        // An empty tab is «Fondos», as it is saved.
        category.SelectedItem = null;
        category.Text = "";
        ScreenBenchTests.Settle();
        Assert.Equal("la pestaña suma +20", note.Text);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Leaving_without_saving_keeps_the_media_as_it_was(bool escape)
    {
        var item = DesignSamples.Image();
        item.Brightness = 15;
        item.Tint = "#00FF00";
        item.TintStrength = 40;
        var window = Show(item, new FakeColorPicker { Answer = "#FF0000" });
        var closed = false;
        window.Closed += (_, _) => closed = true;

        Type(window, "BrightnessField", -70);
        ClickNamed(window, "TintColorButton");
        Click(window, Edge(window, "Left"));
        // Half written: it never parses, and never reaches the media.
        var entry = Named<NumericField>(window, "OffsetYField").FindControl<TextBox>("Entry")!;
        entry.Focus();
        entry.Text = "-";
        ScreenBenchTests.Settle();

        if (escape)
            DialogKeyTests.Hit(window, PhysicalKey.Escape);
        else
            window.Close();

        Assert.True(closed);
        Assert.False(window.Accepted);
        Assert.Equal((15d, "#00FF00", 40d, 0d, 0d),
            (item.Brightness, item.Tint, item.TintStrength, item.OffsetX, item.OffsetY));
    }

    // ── «Al borde» and the magnet ────────────────────────────────

    private static Button Edge(Window window, string tag) =>
        Named<WrapPanel>(window, "EdgeButtons").Children.OfType<Button>().Single(b => Equals(b.Tag, tag));

    /// <summary>A 4:3 picture that fits whole on a 16:9 screen: bars at the sides, and none above.</summary>
    [AvaloniaFact]
    public void The_edge_buttons_put_the_picture_against_each_side_and_it_stays_there()
    {
        var item = DesignSamples.Image();
        var window = Show(item);

        Click(window, Edge(window, "Left"));
        Assert.Equal(-12.5, Value(window, "OffsetXField"));
        Assert.Equal(0, Value(window, "OffsetYField"));
        Click(window, Edge(window, "Right"));
        Assert.Equal(12.5, Value(window, "OffsetXField"));
        // As tall as the screen: top and bottom are the middle.
        Click(window, Edge(window, "Bottom"));
        Assert.Equal(0, Value(window, "OffsetYField"));

        Type(window, "ZoomField", 50);
        Click(window, Edge(window, "Left"));
        Click(window, Edge(window, "Top"));
        Assert.Equal(-31.25, Value(window, "OffsetXField"));
        Assert.Equal(-25, Value(window, "OffsetYField"));
        Click(window, Edge(window, "Bottom"));
        Assert.Equal(25, Value(window, "OffsetYField"));

        ClickNamed(window, "SaveButton");
        Assert.Equal((-0.3125, 0.25), (item.OffsetX, item.OffsetY));
        var again = Show(item);
        Assert.Equal(-31.25, Value(again, "OffsetXField"));
        Assert.Equal("-31,25", Named<NumericField>(again, "OffsetXField").FindControl<TextBox>("Entry")!.Text!.Replace('.', ','));
        again.Close();
    }

    private static (Point Middle, FramedMediaPreview Preview) Grab(Window window)
    {
        var frame = Named<Border>(window, "PreviewFrame");
        frame.BringIntoView();
        ScreenBenchTests.Settle();
        var middle = frame.TranslatePoint(new Point(frame.Bounds.Width / 2, frame.Bounds.Height / 2), window)!.Value;
        window.MouseDown(middle, MouseButton.Left);
        return (middle, Preview(window));
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Dragging_near_the_middle_or_an_edge_holds_there_with_its_guide(bool video)
    {
        var item = video ? DesignSamples.Video() : DesignSamples.Image();
        item.Scaling = MediaScaling.Fit;
        item.Zoom = 0.5;
        var window = Show(item);
        var (middle, preview) = Grab(window);
        double width = preview.ScreenWidth, height = preview.ScreenHeight;
        Assert.Null(preview.Guides.Across);

        // Three pixels off the middle: it goes to the middle, with both guides.
        window.MouseMove(middle + new Point(3, -3));
        ScreenBenchTests.Settle();
        Assert.Equal((0d, 0d), (Value(window, "OffsetXField"), Value(window, "OffsetYField")));
        Assert.True(preview.Guides.Across!.IsVisible);
        Assert.Equal(preview.Screen.X + width / 2, preview.Guides.Across.StartPoint.X, 3);
        Assert.Equal(preview.Screen.Y + height / 2, preview.Guides.Down!.StartPoint.Y, 3);

        // Near the left edge (−31,25 %): held on it, and the guide is the edge.
        window.MouseMove(middle + new Point(-0.3125 * width + 4, 0.1 * height));
        ScreenBenchTests.Settle();
        Assert.Equal(-31.25, Value(window, "OffsetXField"));
        Assert.Equal(10, Value(window, "OffsetYField"), 0);
        Assert.Equal(preview.Screen.X, preview.Guides.Across.StartPoint.X, 3);
        Assert.False(preview.Guides.Down.IsVisible);

        // Away from all of them: free.
        window.MouseMove(middle + new Point(0.1 * width, 0.1 * height));
        ScreenBenchTests.Settle();
        Assert.Equal(10, Value(window, "OffsetXField"), 0);
        Assert.False(preview.Guides.Across.IsVisible);

        window.MouseMove(middle + new Point(2, 2));
        window.MouseUp(middle + new Point(2, 2), MouseButton.Left);
        ScreenBenchTests.Settle();
        Assert.False(preview.Guides.Across.IsVisible);
        Assert.False(preview.Guides.Down.IsVisible);

        // Let go: moving the mouse moves nothing.
        window.MouseMove(middle + new Point(60, 40));
        Assert.Equal((0d, 0d), (Value(window, "OffsetXField"), Value(window, "OffsetYField")));
        window.Close();
    }

    [AvaloniaFact]
    public void The_arrows_move_without_the_magnet()
    {
        var window = Show(DesignSamples.Image());
        Named<Border>(window, "PreviewFrame").Focus();

        DialogKeyTests.Hit(window, PhysicalKey.ArrowRight);

        Assert.True(Value(window, "OffsetXField") > 0);
        Assert.Null(Preview(window).Guides.Across);
        window.Close();
    }

    // ── The shape of the output ──────────────────────────────────

    [AvaloniaTheory]
    [InlineData(16d / 9)]
    [InlineData(3d / 2)]
    [InlineData(9d / 16)]
    public void The_preview_screen_has_the_shape_of_the_output(double ratio)
    {
        OutputCanvas.Main.SetRatio(ratio);
        try
        {
            var item = DesignSamples.Image();
            item.Zoom = 0.5;
            var window = Show(item);
            var preview = Preview(window);

            Assert.Equal(ratio, preview.ScreenWidth / preview.ScreenHeight, 2);
            Assert.True(new Rect(preview.Bounds.Size).Contains(preview.Screen.Deflate(1)), $"{preview.Screen} en {preview.Bounds.Size}");

            // «Al borde» measures on that shape: the left edge of the picture on the left of the screen.
            Click(window, Edge(window, "Left"));
            var canvas = OutputCanvas.Main.Current;
            var drawn = 600 * Math.Min(canvas.Width / 800, canvas.Height / 600) * (800d / 600) * 0.5;
            Assert.Equal(-(canvas.Width - drawn) / (2 * canvas.Width) * 100, Value(window, "OffsetXField"), 1);
            window.Close();
        }
        finally
        {
            OutputCanvas.Main.SetRatio(16d / 9);
        }
    }

    [AvaloniaFact]
    public void The_preview_follows_an_output_that_changes_shape_until_it_closes()
    {
        var window = Show(DesignSamples.Image());
        var preview = Preview(window);
        try
        {
            OutputCanvas.Main.SetRatio(3d / 2);
            ScreenBenchTests.Settle();
            Assert.Equal(1.5, preview.ScreenWidth / preview.ScreenHeight, 2);

            window.Close();
            ScreenBenchTests.Settle();
            OutputCanvas.Main.SetRatio(9d / 16);
            Assert.Equal(1.5, preview.ScreenWidth / preview.ScreenHeight, 2);
        }
        finally
        {
            OutputCanvas.Main.SetRatio(16d / 9);
        }
    }

    // ── What is projected is what the preview shows ──────────────

    [AvaloniaTheory]
    [InlineData(-40, 0, null)]
    [InlineData(30, 0, null)]
    [InlineData(0, 60, "#FF0000")]
    [InlineData(-25, 45, "#00A0FF")]
    public void The_card_and_the_output_show_the_same_colour(int brightness, int strength, string? tint)
    {
        var item = DesignSamples.Image();
        item.Brightness = brightness;
        item.Tint = tint;
        item.TintStrength = strength;

        var view = new ProjectedView();
        byte[] screen;
        using (var drawing = new SlideDrawing(view))
        {
            view.BackgroundMedia = item;
            var clock = Stopwatch.StartNew();
            while (!view.BackgroundImage.IsVisible && clock.Elapsed < TimeSpan.FromSeconds(10))
                drawing.Settle();
            screen = Pixels(drawing.Capture());
        }

        var card = new FramedMediaPreview { Media = item };
        using var cardDrawing = new SlideDrawing(card);
        var shown = Pixels(cardDrawing.Capture());

        // The four parts of the picture and the bars at the sides.
        foreach (var (x, y) in new[] { (600, 200), (1300, 200), (600, 850), (1300, 850), (60, 500), (1860, 500) })
        {
            var at = (y * SlideDrawing.Width + x) * 4;
            for (var channel = 0; channel < 3; channel++)
                Assert.True(Math.Abs(screen[at + channel] - shown[at + channel]) <= 3,
                    $"({x},{y}) canal {channel}: salida {screen[at + channel]}, tarjeta {shown[at + channel]}");
        }
    }

    private static byte[] Pixels(WriteableBitmap frame)
    {
        using (frame)
        using (var pixels = frame.Lock())
        {
            var bytes = new byte[pixels.RowBytes * frame.PixelSize.Height];
            System.Runtime.InteropServices.Marshal.Copy(pixels.Address, bytes, 0, bytes.Length);
            return bytes;
        }
    }

    // ── «Reproducir» ─────────────────────────────────────────────

    /// <summary>A video item over its own copy of the test pattern, so its file can be asked for.</summary>
    private static MediaItem Playable(string path) => new()
    {
        Id = 2,
        Name = "prueba",
        Type = MediaType.Video,
        Path = path,
        Category = "Fondos",
        EndBehavior = VideoEndBehavior.Stop,
        Volume = 100,
    };

    private sealed class WithVideo : IDisposable
    {
        private readonly IVideoEngine? _before = PlatformServices.Video;

        public WithVideo(LibVLC engine)
        {
            PlatformServices.Video = new VideoEngine(engine);
            Copy = Path.Combine(Path.GetTempPath(), $"ecclesiacast-prueba-{Guid.NewGuid():N}.mp4");
            File.Copy(VideoEngineForTests.TestVideo, Copy);
        }

        public string Copy { get; }

        public void Dispose()
        {
            PlatformServices.Video = _before;
            try { File.Delete(Copy); }
            catch (IOException) { }
        }
    }

    private static void WaitFor(Func<bool> condition, string what)
    {
        var clock = Stopwatch.StartNew();
        while (!condition() && clock.Elapsed < TimeSpan.FromSeconds(20))
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(5);
        }
        Assert.True(condition(), what);
    }

    /// <summary>Nobody holds the file open for reading: a player that was let go.</summary>
    private static bool IsFree(string path)
    {
        try
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    [AvaloniaFact]
    public void Play_shows_the_video_with_no_sound_and_stop_lets_it_go()
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina.");
            return;
        }

        using var video = new WithVideo(engine);
        var item = Playable(video.Copy);
        var window = Show(item);
        var button = Named<Button>(window, "PlayPreviewButton");
        Assert.True(button.IsVisible);

        Click(window, button);

        var surface = Preview(window).VideoSurface!;
        WaitFor(() => surface.FramesDrawn > 0, "El video no dibujó nada.");
        Assert.True(surface.OpenedSilent);
        Assert.Equal("Detener", Named<TextBlock>(window, "PlayText").Text);
        // The media itself is not muted: only what the preview plays.
        Assert.False(item.Muted);
        // The arrows work right away, as before the click.
        Assert.True(Named<Border>(window, "PreviewFrame").IsFocused);

        // Changing the framing does not start it again, nor open another player.
        Type(window, "ZoomField", 150);
        Type(window, "BrightnessField", -30);
        Assert.Same(surface, Preview(window).VideoSurface);
        Assert.True(surface.HasPlayer);
        Assert.True(Preview(window).Veils.Brightness!.ZIndex > surface.ZIndex);

        // A new cut starts it from there.
        Type(window, "TrimStartField", 2);
        WaitFor(() => surface.State.Position >= TimeSpan.FromSeconds(1.9), "No volvió a empezar en el recorte.");
        Assert.True(surface.OpenedSilent);

        Click(window, button);

        Assert.Null(Preview(window).VideoSurface);
        Assert.False(surface.HasPlayer);
        Assert.Equal("Reproducir", Named<TextBlock>(window, "PlayText").Text);
        WaitFor(() => IsFree(video.Copy), "El archivo quedó abierto.");
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData("save")]
    [InlineData("cancel")]
    [InlineData("escape")]
    [InlineData("close")]
    public void Closing_in_any_way_lets_the_player_and_the_file_go(string how)
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina.");
            return;
        }

        using var video = new WithVideo(engine);
        var window = Show(Playable(video.Copy));
        ClickNamed(window, "PlayPreviewButton");
        var surface = Preview(window).VideoSurface!;
        WaitFor(() => surface.FramesDrawn > 0, "El video no dibujó nada.");

        switch (how)
        {
            case "save": ClickNamed(window, "SaveButton"); break;
            case "cancel": ClickNamed(window, "CancelButton"); break;
            case "escape": DialogKeyTests.Hit(window, PhysicalKey.Escape); break;
            default: window.Close(); break;
        }
        ScreenBenchTests.Settle();

        Assert.False(surface.HasPlayer);
        Assert.Null(Preview(window).VideoSurface);
        WaitFor(() => IsFree(video.Copy), "El archivo quedó abierto.");
    }

    [AvaloniaFact]
    public void The_video_on_the_screen_goes_on_while_the_same_file_is_previewed()
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina.");
            return;
        }

        using var video = new WithVideo(engine);
        var live = new VlcVideoSurface { HoldFade = TimeSpan.Zero };
        var screen = new Window { Width = 640, Height = 360, Content = live };
        screen.Show();
        var item = Playable(video.Copy);
        item.EndBehavior = VideoEndBehavior.Loop;
        item.Muted = true;
        try
        {
            live.Show(item);
            WaitFor(() => live.FramesDrawn > 0, "El video en vivo no arrancó.");

            void GoesOn(string when)
            {
                var drawn = live.FramesDrawn;
                WaitFor(() => live.FramesDrawn > drawn + 3 && live.State.IsPlaying, $"El vivo se frenó {when}.");
            }

            var window = Show(item);
            ClickNamed(window, "PlayPreviewButton");
            var preview = Preview(window).VideoSurface!;
            WaitFor(() => preview.FramesDrawn > 0, "La vista previa no arrancó.");
            GoesOn("al reproducir la vista previa");

            Type(window, "ZoomField", 200);
            Type(window, "TrimStartField", 1);
            GoesOn("al editar");

            ClickNamed(window, "PlayPreviewButton");
            GoesOn("al detener la vista previa");
            ClickNamed(window, "PlayPreviewButton");
            window.Close();
            GoesOn("al cerrar");
            Assert.True(live.HasPlayer);
        }
        finally
        {
            screen.Close();
            live.Dispose();
        }
    }

    [AvaloniaFact]
    public void Opening_and_closing_while_it_plays_keeps_no_player_and_no_memory()
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina.");
            return;
        }

        using var video = new WithVideo(engine);
        var item = Playable(video.Copy);

        List<VlcVideoSurface> surfaces = [];
        void OpenPlayClose()
        {
            var window = Show(item);
            ClickNamed(window, "PlayPreviewButton");
            var surface = Preview(window).VideoSurface!;
            WaitFor(() => surface.FramesDrawn > 0, "El video no dibujó nada.");
            surfaces.Add(surface);
            window.Close();
            ScreenBenchTests.Settle();
        }

        long Memory()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            using var process = Process.GetCurrentProcess();
            return process.PrivateMemorySize64;
        }

        // The first times LibVLC fills its own caches.
        for (var i = 0; i < 5; i++)
            OpenPlayClose();
        var before = Memory();
        for (var i = 0; i < 25; i++)
            OpenPlayClose();
        var after = Memory();

        Assert.All(surfaces, surface => Assert.False(surface.HasPlayer));
        Assert.True(after - before < 150L * 1024 * 1024, $"La memoria creció {(after - before) / 1024 / 1024} MB en 25 veces.");
        WaitFor(() => IsFree(video.Copy), "El archivo quedó abierto.");
    }

    [AvaloniaTheory]
    [InlineData(MediaType.Image)]
    [InlineData(MediaType.YouTube)]
    public void Only_a_video_file_offers_to_play(MediaType type)
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina.");
            return;
        }

        using var video = new WithVideo(engine);
        var item = DesignSamples.Image();
        item.Type = type;

        var window = Show(item);

        Assert.False(Named<Button>(window, "PlayPreviewButton").IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void With_no_video_engine_there_is_no_play_button()
    {
        var before = PlatformServices.Video;
        PlatformServices.Video = null;
        try
        {
            var window = Show(DesignSamples.Video());
            Assert.False(Named<Button>(window, "PlayPreviewButton").IsVisible);
            window.Close();
        }
        finally
        {
            PlatformServices.Video = before;
        }
    }

    // ── A short screen, every language ───────────────────────────

    [AvaloniaTheory]
    [InlineData("es")]
    [InlineData("en")]
    [InlineData("it")]
    [InlineData("pt-BR")]
    [InlineData("qps-ploc")]
    public void Nothing_is_cut_on_a_short_screen(string language)
    {
        using var _ = new LanguageSettingsTests.InLanguage(language);
        foreach (var (width, height, scaling) in new[] { (1366, 728, 1.0), (1920, 1008, 1.5), (1366, 728, 1.5) })
        {
            var room = ScreenFit.Room(width, height, scaling);
            var window = Show(DesignSamples.Video(), tab: _ => -100);
            window.MaxHeight = room.Height;
            ScreenBenchTests.Settle();

            // The layout rounds to whole pixels.
            Assert.True(window.Bounds.Height <= room.Height + 1, $"{window.Bounds.Height} en {room.Height}");
            foreach (var name in new[] { "SaveButton", "CancelButton" })
            {
                var button = Named<Button>(window, name);
                var corner = button.TranslatePoint(new Point(button.Bounds.Width, button.Bounds.Height), window)!.Value;
                Assert.True(corner.X <= window.Bounds.Width && corner.Y <= window.Bounds.Height, $"{name}: {corner}");
            }

            var scroll = Named<ScrollViewer>(window, "Columns");
            var controls = scroll.GetVisualDescendants().OfType<Control>()
                .Where(c => c is Button or TextBlock or ComboBox or CheckBox or NumericField && c.IsEffectivelyVisible);
            foreach (var control in controls)
            {
                // Sideways nothing scrolls: it has to be inside as it is (that its letters are whole is in the review's test).
                var at = control.TranslatePoint(default, scroll)!.Value;
                Assert.True(at.X >= -0.5 && at.X + control.Bounds.Width <= scroll.Bounds.Width + 0.5,
                    $"{language} {control.GetType().Name} {control.Name} {(control as TextBlock)?.Text}: {at.X}+{control.Bounds.Width}");
            }

            // And down, the last thing is reached by scrolling.
            var last = scroll.GetVisualDescendants().OfType<Button>().Last(b => b.Name == "LocationButton");
            last.BringIntoView();
            ScreenBenchTests.Settle();
            var place = last.TranslatePoint(default, scroll)!.Value;
            Assert.True(place.Y >= -0.5 && place.Y + last.Bounds.Height <= scroll.Bounds.Height + 0.5, $"{place}");
            window.Close();
        }
    }
}
