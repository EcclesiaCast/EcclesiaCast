using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.ScreenSamples;
using LibVLCSharp.Shared;
using MediaType = EcclesiaCast.Core.Media.MediaType;
using Path = System.IO.Path;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>What the review of batch 28aa added: the player when things go wrong, and the preview against the output.</summary>
public sealed partial class MediaInspectorWindowTests
{
    // ── The player ───────────────────────────────────────────────

    /// <summary>
    /// A file with sound (a WAV of silence, through VLC's «dummy» output: nothing
    /// is ever heard): the preview decodes none of it, not even at the start or
    /// at a new cut, while the same file played with sound does.
    /// </summary>
    [AvaloniaFact]
    public void Not_one_block_of_sound_is_decoded_in_the_preview()
    {
        if (VideoEngineForTests.Engine is null)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina.");
            return;
        }

        using var engine = new LibVLC("--no-osd", "--quiet", "--no-volume-save", "--aout=dummy");
        using var video = new WithVideo(engine);
        var sound = video.Copy + ".wav";
        File.WriteAllBytes(sound, SilentWave(seconds: 4));
        try
        {
            var item = Playable(sound);

            var loud = new VlcVideoSurface { HoldFade = TimeSpan.Zero };
            loud.Show(item);
            WaitFor(() => loud.SoundDecoded > 0, "La prueba no sirve: el archivo no trae sonido.");
            loud.Dispose();

            var window = Show(item);
            ClickNamed(window, "PlayPreviewButton");
            var surface = Preview(window).VideoSurface!;
            WaitFor(() => surface.State.Position > TimeSpan.FromSeconds(0.3), "No arrancó.");
            Assert.Equal(0, surface.SoundDecoded);

            Type(window, "TrimStartField", 1);
            WaitFor(() => surface.State.Position > TimeSpan.FromSeconds(1.2), "No volvió a arrancar.");
            Assert.Equal(0, surface.SoundDecoded);

            // The sound the media will have on the screen is not the preview's business.
            Named<Slider>(window, "VolSlider").Value = 60;
            Named<CheckBox>(window, "MuteCheck").IsChecked = false;
            Type(window, "ZoomField", 120);
            Assert.Equal(0, surface.SoundDecoded);
            window.Close();
        }
        finally
        {
            File.Delete(sound);
        }
    }

    private static byte[] SilentWave(int seconds)
    {
        const int Rate = 8000;
        var length = Rate * 2 * seconds;
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write("RIFF"u8);
        writer.Write(36 + length);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(Rate);
        writer.Write(Rate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(length);
        writer.Write(new byte[length]);
        return stream.ToArray();
    }

    [AvaloniaFact]
    public void Closing_while_it_is_still_opening_neither_waits_nor_leaves_anything()
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina.");
            return;
        }

        using var video = new WithVideo(engine);
        List<VlcVideoSurface> surfaces = [];
        foreach (var wait in new[] { 0, 0, 0, 5, 10, 20, 40, 60, 80, 120 })
        {
            var window = Show(Playable(video.Copy));
            ClickNamed(window, "PlayPreviewButton");
            surfaces.Add(Preview(window).VideoSurface!);
            Thread.Sleep(wait);

            var closing = Stopwatch.StartNew();
            window.Close();
            Assert.True(closing.Elapsed < TimeSpan.FromSeconds(5), $"Cerrar tardó {closing.Elapsed}.");
            ScreenBenchTests.Settle();
        }

        Assert.All(surfaces, surface => Assert.False(surface.HasPlayer));
        // A frame that was on its way is dropped, not drawn on what was closed.
        Assert.All(surfaces, surface => Assert.Null(surface.Surface.Source));
        WaitFor(() => IsFree(video.Copy), "El archivo quedó abierto.");
    }

    [AvaloniaFact]
    public void Closing_the_window_it_came_from_lets_the_player_go()
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina.");
            return;
        }

        using var video = new WithVideo(engine);
        var main = new Window { Width = 400, Height = 300 };
        main.Show();
        var window = MediaInspectorSample.Make(Playable(video.Copy), new FakeColorPicker());
        window.Show(main);
        ScreenBenchTests.Settle();
        ClickNamed(window, "PlayPreviewButton");
        var surface = Preview(window).VideoSurface!;
        WaitFor(() => surface.FramesDrawn > 0, "El video no dibujó nada.");

        main.Close();
        ScreenBenchTests.Settle();

        Assert.False(window.IsVisible);
        Assert.False(surface.HasPlayer);
        WaitFor(() => IsFree(video.Copy), "El archivo quedó abierto.");
    }

    [AvaloniaTheory]
    [InlineData("missing")]
    [InlineData("garbage")]
    [InlineData("cut")]
    [InlineData("past the end")]
    public void A_file_that_cannot_be_played_leaves_the_poster_and_closes_at_once(string trouble)
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina.");
            return;
        }

        using var video = new WithVideo(engine);
        var bytes = File.ReadAllBytes(video.Copy);
        switch (trouble)
        {
            case "missing": File.Delete(video.Copy); break;
            case "garbage": File.WriteAllBytes(video.Copy, Enumerable.Range(0, 50_000).Select(i => (byte)(i * 31)).ToArray()); break;
            case "cut": File.WriteAllBytes(video.Copy, bytes[..(bytes.Length / 3)]); break;
        }

        var item = Playable(video.Copy);
        item.ThumbnailPath = DesignSamples.Video().ThumbnailPath;
        if (trouble == "past the end")
            item.TrimStart = 60;
        var window = Show(item);
        ClickNamed(window, "PlayPreviewButton");
        var surface = Preview(window).VideoSurface!;
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < TimeSpan.FromSeconds(1))
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(5);
        }

        Assert.True(Preview(window).Picture.IsVisible);
        Type(window, "ZoomField", 140);
        clock.Restart();
        ClickNamed(window, "PlayPreviewButton");
        Assert.Null(Preview(window).VideoSurface);
        ClickNamed(window, "PlayPreviewButton");
        window.Close();
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5), $"Tardó {clock.Elapsed}.");
        Assert.False(surface.HasPlayer);
        if (trouble != "missing")
            WaitFor(() => IsFree(video.Copy), "El archivo quedó abierto.");
    }

    [AvaloniaFact]
    public void Another_media_or_none_lets_the_player_go()
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina.");
            return;
        }

        using var video = new WithVideo(engine);
        var other = Playable(video.Copy);
        other.Id = 77;
        foreach (var next in new[] { null, DesignSamples.Image(), other })
        {
            var window = Show(Playable(video.Copy));
            var preview = Preview(window);
            ClickNamed(window, "PlayPreviewButton");
            var surface = preview.VideoSurface!;
            WaitFor(() => surface.FramesDrawn > 0, "El video no dibujó nada.");

            preview.Media = next;

            Assert.False(surface.HasPlayer);
            Assert.False(preview.IsPlayingVideo);
            WaitFor(() => IsFree(video.Copy), "El archivo quedó abierto.");
            window.Close();
        }
    }

    // ── A video with no poster ───────────────────────────────────

    [AvaloniaFact]
    public void A_video_with_no_poster_is_framed_by_its_frames_once_it_plays()
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina.");
            return;
        }

        using var video = new WithVideo(engine);
        var item = Playable(video.Copy);
        item.Zoom = 0.5;
        item.FillColor = "#FF0000";
        var window = Show(item);
        var preview = Preview(window);
        Assert.Null(preview.PictureShape);
        Click(window, Edge(window, "Left"));
        Assert.Equal(0, Value(window, "OffsetXField"));
        Assert.Null(ShownFill(preview));

        ClickNamed(window, "PlayPreviewButton");
        var surface = preview.VideoSurface!;
        WaitFor(() => surface.FramesDrawn > 0, "El video no dibujó nada.");
        ScreenBenchTests.Settle();

        // What it leaves uncovered has its colour, as on the output.
        Assert.Equal(Colors.Red, ((ISolidColorBrush)ShownFill(preview)!.Fill!).Color);
        Click(window, Edge(window, "Left"));
        Click(window, Edge(window, "Bottom"));
        Assert.Equal(-25, Value(window, "OffsetXField"));
        // Its frames are a little taller than 16:9: half of them is a bit more than half the screen.
        Assert.Equal(23.33, Value(window, "OffsetYField"), 6);

        ClickNamed(window, "PlayPreviewButton");
        Assert.Null(ShownFill(preview));
        window.Close();
    }

    private static Rectangle? ShownFill(FramedMediaPreview preview) =>
        preview.GetVisualDescendants().OfType<Rectangle>()
            .SingleOrDefault(r => r is { IsVisible: true, ZIndex: 0 } && r.Parent == preview.Picture.Parent);

    [AvaloniaFact]
    public void The_same_video_blurred_moves_in_the_bars_as_on_the_output()
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina.");
            return;
        }

        using var video = new WithVideo(engine);
        var item = Playable(video.Copy);
        item.ThumbnailPath = DesignSamples.Video().ThumbnailPath;
        item.Zoom = 0.6;
        item.FillMediaId = MediaItem.FillWithSelfId;
        var window = Show(item);
        ClickNamed(window, "PlayPreviewButton");
        var surface = Preview(window).VideoSurface!;

        WaitFor(() => surface.Backdrop.IsVisible, "Los bordes no tienen el video desenfocado.");
        window.Close();
    }

    // ── The numbers, typed ───────────────────────────────────────

    /// <summary>Typed with the keyboard, over what the box had.</summary>
    private static void Write(Window window, string field, string text)
    {
        var entry = Named<NumericField>(window, field).FindControl<TextBox>("Entry")!;
        entry.Focus();
        entry.SelectAll();
        ScreenBenchTests.Settle();
        DialogKeyTests.Hit(window, PhysicalKey.Backspace);
        if (text.Length > 0)
            window.KeyTextInput(text);
        ScreenBenchTests.Settle();
    }

    [AvaloniaTheory]
    [InlineData("12,25", 12.25)]
    [InlineData("12.25", 12.25)]
    [InlineData("-7,5", -7.5)]
    [InlineData("12,", 12)]
    [InlineData("3,456", 3.46)]
    [InlineData("5000", 1000)]
    // What is no number yet keeps the one before.
    [InlineData("", 10)]
    [InlineData("-", 10)]
    [InlineData("abc", 10)]
    [InlineData("NaN", 10)]
    public void What_is_typed_in_a_shift_is_saved_or_leaves_the_one_before(string typed, double expected)
    {
        foreach (var language in new[] { "es", "en" })
        {
            using var _ = new LanguageSettingsTests.InLanguage(language);

            // Straight to «Guardar», with the box as it was left.
            var item = DesignSamples.Image();
            item.OffsetX = 0.1;
            var window = Show(item);
            Write(window, "OffsetXField", typed);
            ClickNamed(window, "SaveButton");
            Assert.Equal(expected / 100, item.OffsetX, 6);

            // On to another field: the box says what it kept.
            var again = DesignSamples.Image();
            again.OffsetX = 0.1;
            window = Show(again);
            Write(window, "OffsetXField", typed);
            Named<NumericField>(window, "OffsetYField").FindControl<TextBox>("Entry")!.Focus();
            ScreenBenchTests.Settle();
            Assert.Equal(NumberFieldText.Format(expected, 2),
                Named<NumericField>(window, "OffsetXField").FindControl<TextBox>("Entry")!.Text);

            // And cancelled, nothing reaches the media.
            DialogKeyTests.Hit(window, PhysicalKey.Escape);
            Assert.Equal(0.1, again.OffsetX, 6);
        }
    }

    [AvaloniaFact]
    public void Opening_and_saving_gives_no_colour_to_a_media_without_one()
    {
        foreach (var item in new[] { DesignSamples.Image(), DesignSamples.Video() })
        {
            // Not even with a tab that adds its own.
            var window = Show(item, tab: _ => -35);
            ClickNamed(window, "SaveButton");
            Assert.Equal((0d, null, 0d), (item.Brightness, item.Tint, item.TintStrength));
        }
    }

    [AvaloniaFact]
    public void Sliding_sideways_on_a_trackpad_is_no_zoom()
    {
        var window = Show(DesignSamples.Image());
        var (middle, _) = Grab(window);
        window.MouseUp(middle, MouseButton.Left);

        window.MouseWheel(middle, new Vector(1, 0));
        Assert.Equal(100, Value(window, "ZoomField"));
        window.MouseWheel(middle, new Vector(0, 1));
        Assert.True(Value(window, "ZoomField") > 100);
        window.Close();
    }

    // ── «Al borde» with pictures of every shape ──────────────────

    /// <summary>Asked in the window and looked at on the output, where a pixel more or less is seen.</summary>
    [AvaloniaTheory]
    [InlineData(100, 80)]
    [InlineData(3000, 500)]
    [InlineData(500, 3000)]
    public void The_edges_of_a_small_a_wide_and_a_tall_picture_touch_those_of_the_screen(int width, int height)
    {
        var path = TwoTones(width, height);
        foreach (var ratio in new[] { 16d / 9, 3d / 2, 9d / 16 })
        {
            OutputCanvas.Main.SetRatio(ratio);
            var canvas = OutputCanvas.Main.Current;
            var view = new ProjectedView();
            var host = new Window { Width = canvas.Width, Height = canvas.Height, WindowDecorations = WindowDecorations.None, Content = view };
            host.Show();
            try
            {
                foreach (var scaling in new[] { MediaScaling.Fill, MediaScaling.Fit, MediaScaling.Stretch })
                foreach (var zoom in new[] { 0.4, 1.7 })
                {
                    var item = new MediaItem { Id = 1, Name = "forma", Type = MediaType.Image, Path = path, Category = "Fondos", Scaling = scaling, Zoom = zoom };
                    var window = Show(item);
                    foreach (var side in new[] { "Left", "Top", "Right", "Bottom" })
                    {
                        Edge(window, side).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                        ScreenBenchTests.Settle();
                        var saved = item.Clone();
                        saved.OffsetX = Value(window, "OffsetXField") / 100;
                        saved.OffsetY = Value(window, "OffsetYField") / 100;
                        view.BackgroundMedia = saved;
                        WaitFor(() => view.BackgroundImage is { IsVisible: true, Source: not null }, "La salida no dibujó la imagen.");
                        ScreenBenchTests.Settle();

                        var picture = view.BackgroundImage;
                        var drawn = new Rect(picture.Bounds.Size).TransformToAABB(picture.TransformToVisual(view)!.Value);
                        var off = side switch
                        {
                            "Left" => drawn.X,
                            "Top" => drawn.Y,
                            "Right" => drawn.Right - canvas.Width,
                            _ => drawn.Bottom - canvas.Height,
                        };
                        Assert.True(Math.Abs(off) < 1, $"{width}×{height} {scaling} {zoom} en {ratio:0.00}, {side}: queda a {off:0.00} píxeles ({drawn})");
                    }
                    window.Close();
                }
            }
            finally
            {
                host.Close();
                OutputCanvas.Main.SetRatio(16d / 9);
            }
        }
    }

    // ── The preview against the output, with the blur ────────────

    [AvaloniaTheory]
    [InlineData(16d / 9, 60)]
    [InlineData(3d / 2, 60)]
    [InlineData(9d / 16, 60)]
    [InlineData(16d / 9, 0)]
    [InlineData(3d / 2, 0)]
    [InlineData(9d / 16, 0)]
    public void The_preview_looks_like_the_output_with_its_blur_and_both_veils(double ratio, double blur)
    {
        OutputCanvas.Main.SetRatio(ratio);
        try
        {
            var item = new MediaItem
            {
                Id = 1, Name = "tonos", Type = MediaType.Image, Path = TwoTones(1600, 1000), Category = "Fondos",
                Scaling = MediaScaling.Fill, Zoom = 0.8, OffsetX = 0.05, FillColor = "#204060",
                Brightness = -20, Tint = "#FF8000", TintStrength = 25, Blur = blur,
            };
            var canvas = OutputCanvas.Main.Current;

            // The output, at the size of its canvas and with the brightness of the tab.
            var view = new ProjectedView { BackgroundBrightness = -15, BackgroundBlur = blur };
            var host = new Window
            {
                Width = canvas.Width, Height = canvas.Height, Background = Brushes.Black,
                WindowDecorations = WindowDecorations.None, Content = view,
            };
            host.Show();
            view.BackgroundMedia = item;
            WaitFor(() => view.BackgroundImage.IsVisible, "La salida no dibujó la imagen.");
            ScreenBenchTests.Settle();
            using var output = host.CaptureRenderedFrame()!;
            host.Close();

            var window = Show(item, tab: _ => -15);
            var preview = Preview(window);
            preview.BringIntoView();
            ScreenBenchTests.Settle();
            using var shown = window.CaptureRenderedFrame()!;
            var corner = preview.TranslatePoint(preview.Screen.TopLeft, window)!.Value;
            var screen = new Rect(corner, preview.Screen.Size);
            window.Close();

            // Each pixel of the preview against the piece of the output it stands for, away from the white outline.
            double sum = 0, worst = 0;
            var count = 0;
            for (var y = (int)screen.Y + 4; y < screen.Bottom - 4; y++)
            for (var x = (int)screen.X + 4; x < screen.Right - 4; x++)
            {
                var small = Average(shown, new Rect(x, y, 1, 1));
                var big = Average(output, new Rect(
                    (x - screen.X) / screen.Width * canvas.Width, (y - screen.Y) / screen.Height * canvas.Height,
                    canvas.Width / screen.Width, canvas.Height / screen.Height));
                var away = Math.Max(Math.Abs(small.R - big.R), Math.Max(Math.Abs(small.G - big.G), Math.Abs(small.B - big.B)));
                sum += away;
                worst = Math.Max(worst, away);
                count++;
            }

            TestContext.Current.TestOutputHelper?.WriteLine($"{ratio:0.00} {blur}: media {sum / count:0.00}, peor {worst:0}");
            Assert.True(count > 5000);
            Assert.True(sum / count < 2.5, $"Se apartan {sum / count:0.00} de media (peor {worst:0}).");
        }
        finally
        {
            OutputCanvas.Main.SetRatio(16d / 9);
        }
    }

    /// <summary>The video's blur is the output's too, in proportion, whatever the size of the box.</summary>
    [AvaloniaTheory]
    [InlineData(16d / 9)]
    [InlineData(3d / 2)]
    [InlineData(9d / 16)]
    public void The_video_is_blurred_in_the_preview_in_the_proportion_of_the_output(double ratio)
    {
        if (VideoEngineForTests.Engine is not { } engine)
        {
            Assert.Skip("LibVLC no se pudo cargar en esta máquina.");
            return;
        }

        using var video = new WithVideo(engine);
        OutputCanvas.Main.SetRatio(ratio);
        var canvas = OutputCanvas.Main.Current;
        var item = Playable(video.Copy);
        item.Blur = 50;
        item.Muted = true;
        var live = new VlcVideoSurface { HoldFade = TimeSpan.Zero };
        var host = new Window { Width = canvas.Width, Height = canvas.Height, Content = live };
        try
        {
            host.Show();
            live.Show(item);
            live.SetBlur(item.Blur);
            var window = Show(item);
            ClickNamed(window, "PlayPreviewButton");
            var preview = Preview(window);
            var surface = preview.VideoSurface!;
            WaitFor(() => live.FramesDrawn > 0 && surface.FramesDrawn > 0, "No dibujaron los dos.");
            ScreenBenchTests.Settle();

            static double Radius(VlcVideoSurface s) => ((BlurEffect)s.Surface.Effect!).Radius;
            Assert.Equal(Radius(live) / canvas.Width, Radius(surface) / preview.ScreenWidth, 0.0001);

            // Moved while it plays: it follows.
            Type(window, "BlurField", 100);
            live.SetBlur(100);
            Assert.Equal(Radius(live) / canvas.Width, Radius(surface) / preview.ScreenWidth, 0.0001);
            Type(window, "BlurField", 0);
            Assert.Null(surface.Surface.Effect);
            window.Close();
        }
        finally
        {
            host.Close();
            OutputCanvas.Main.SetRatio(16d / 9);
        }
    }

    private static unsafe (double R, double G, double B) Average(WriteableBitmap frame, Rect piece)
    {
        using var pixels = frame.Lock();
        double r = 0, g = 0, b = 0;
        var count = 0;
        var right = Math.Min(frame.PixelSize.Width, Math.Max((int)piece.X + 1, (int)piece.Right));
        var bottom = Math.Min(frame.PixelSize.Height, Math.Max((int)piece.Y + 1, (int)piece.Bottom));
        for (var y = (int)piece.Y; y < bottom; y++)
        for (var x = (int)piece.X; x < right; x++)
        {
            var at = (byte*)pixels.Address + (long)y * pixels.RowBytes + x * 4;
            var rgba = pixels.Format == PixelFormat.Rgba8888;
            r += at[rgba ? 0 : 2];
            g += at[1];
            b += at[rgba ? 2 : 0];
            count++;
        }
        return (r / count, g / count, b / count);
    }

    /// <summary>A picture of that size: light on the left, dark on the right, with a band across.</summary>
    private static unsafe string TwoTones(int width, int height)
    {
        var path = Path.Combine(Path.GetTempPath(), $"ecclesiacast-prueba-tonos-{width}x{height}.png");
        if (File.Exists(path))
            return path;

        using var bitmap = new WriteableBitmap(new PixelSize(width, height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        using (var pixels = bitmap.Lock())
        {
            for (var y = 0; y < height; y++)
            {
                var row = (uint*)((byte*)pixels.Address + (long)y * pixels.RowBytes);
                for (var x = 0; x < width; x++)
                    row[x] = y > height * 0.4 && y < height * 0.6 ? 0xFF30A050 : x < width / 2 ? 0xFFF0E0D0 : 0xFF202830;
            }
        }
        bitmap.Save(path, PngBitmapEncoderOptions.Default);
        return path;
    }

    // ── Nothing runs out of its column ───────────────────────────

    [AvaloniaTheory]
    [InlineData("es")]
    [InlineData("en")]
    [InlineData("it")]
    [InlineData("pt-BR")]
    [InlineData("qps-ploc")]
    public void No_control_runs_out_of_its_column_nor_are_its_letters_cut(string language)
    {
        using var _ = new LanguageSettingsTests.InLanguage(language);
        List<string> wrong = [];
        foreach (var item in new[] { DesignSamples.Image(), DesignSamples.Video() })
        {
            var window = Show(item, tab: _ => -100);
            if (item.Type == MediaType.Image)
                Named<ComboBox>(window, "ImageEndBox").SelectedIndex = 2;
            ScreenBenchTests.Settle();
            Assert.True(Named<StackPanel>(window, "NextPanel").IsVisible);

            var columns = ((Grid)Named<ScrollViewer>(window, "Columns").Content!).Children.OfType<StackPanel>().ToList();
            Assert.Equal(2, columns.Count);
            foreach (var column in columns)
            foreach (var control in column.GetVisualDescendants().OfType<Control>())
            {
                if (control is not (Button or TextBlock or ComboBox or CheckBox or NumericField) || !control.IsEffectivelyVisible
                    || control.FindAncestorOfType<Slider>() is not null)
                    continue;
                var at = control.TranslatePoint(default, column)!.Value;
                // The width a control asks for is cut to what it is given; that of its letters is not.
                var asks = control is TextBlock text ? text.TextLayout.Width : 0;
                if (at.X < -0.5 || at.X + control.Bounds.Width > column.Bounds.Width + 0.5 || control.Bounds.Width < asks - 0.5)
                    wrong.Add($"{item.Type} {control.GetType().Name} {control.Name} «{(control as TextBlock)?.Text}»: "
                        + $"{at.X:0}+{control.Bounds.Width:0} (pide {asks:0}) en {column.Bounds.Width:0}");
            }

            if (Environment.GetEnvironmentVariable("ECCLESIACAST_PRUEBA_DIBUJOS") is { Length: > 0 } folder)
            {
                using var frame = window.CaptureRenderedFrame()!;
                frame.Save(Path.Combine(folder, $"medio-{item.Type}-{language}.png"), PngBitmapEncoderOptions.Default);
            }
            window.Close();
        }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }
}
