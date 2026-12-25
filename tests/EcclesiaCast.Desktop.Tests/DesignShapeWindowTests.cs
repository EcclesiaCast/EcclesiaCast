using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;
using Microsoft.Extensions.DependencyInjection;
using Sample = EcclesiaCast.ScreenSamples.LibrarySamples.Sample;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Designing in the shape of the screen (batch 28ac, WPF's tanda U): the
/// question, the bar and the five editors on screens of several shapes.
/// </summary>
public sealed class DesignShapeWindowTests
{
    /// <summary>The main output with a shape, and 16:9 again at the end.</summary>
    internal sealed class Screen : IDisposable
    {
        public Screen(double ratio) => OutputCanvas.Main.SetRatio(ratio);

        public void Dispose() => OutputCanvas.Main.SetRatio(16d / 9);
    }

    public static TheoryData<double, string> Others => new()
    {
        { 1152d / 768, "3:2" }, { 9d / 16, "9:16" }, { 2.5, "2,5:1" },
    };

    private static T Named<T>(Window window, string name) where T : Control => window.FindControl<T>(name)!;

    private static DesignShapeBar Bar(Window window) => Named<DesignShapeBar>(window, "ShapeBar");

    private static void Press(Button button)
    {
        Assert.True(button.IsEffectivelyVisible && button.IsEffectivelyEnabled);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
    }

    private static void Settle()
    {
        ScreenBenchTests.Settle();
        ScreenBenchTests.Settle();
    }

    // ── La pregunta ──────────────────────────────────────────────

    /// <summary>Writes down what is asked and answers it (-1: closed).</summary>
    private sealed class Asked(int answer = 0) : ITextPrompt
    {
        public int Answer { get; set; } = answer;

        public List<(string Title, string Message, IReadOnlyList<string> Options)> Questions { get; } = [];

        public int Choose(string title, string message, IReadOnlyList<string> options)
        {
            Questions.Add((title, message, options));
            return Answer;
        }

        public string? Ask(string title, string message, string initialValue = "") => null;

        public (int Index, bool Repeat) ChooseAndRemember(
            string title, string message, IReadOnlyList<string> options, string? rememberLabel) => (-1, false);

        public (string First, string Second)? AskTwo(
            string title, string firstLabel, string firstValue, string secondLabel, string secondValue) => null;

        public VersesRequest? AskVerses(string title, string message, VersesRequest start, bool withOptions,
            Func<string, string?, string?> problemOf, IReadOnlyList<string>? versions = null) => null;
    }

    private static SongRepository Library() => new(DesignSamples.NewLibrary().Database);

    [AvaloniaFact]
    public void A_song_is_asked_once_and_the_answer_stays_with_it_after_reopening()
    {
        using var led = new Screen(1.5);
        var songs = Library();
        var prompt = new Asked(answer: 1);
        // As the songs from before 1.7.0: with no shape kept.
        var song = songs.Save(DesignerSamples.Song());
        Assert.Null(song.DesignOnScreenShape);

        Assert.Equal(SlideCanvas.Design, DesignShapeQuestion.For(song, songs, prompt));
        var (title, message, options) = Assert.Single(prompt.Questions);
        Assert.Equal("Forma del diseño", title);
        Assert.Equal("Tu pantalla no es 16:9 (es 3:2). ¿En qué forma querés diseñar esta canción?\n\n"
                     + "Queda guardado; en el editor se puede cambiar cuando quieras.", message);
        Assert.Equal(["En la forma de tu pantalla (3:2)", "En 16:9, como siempre"], options);

        Assert.Equal(SlideCanvas.Design, DesignShapeQuestion.For(songs.Get(song.Id)!, songs, prompt));
        Assert.Single(prompt.Questions);

        // Saved again with its slides, it still remembers.
        songs.Save(songs.Get(song.Id)!);
        Assert.False(songs.Get(song.Id)!.DesignOnScreenShape);
    }

    [AvaloniaFact]
    public void Closing_the_question_goes_with_the_screen_and_keeps_nothing()
    {
        using var led = new Screen(1.5);
        var songs = Library();
        var prompt = new Asked(answer: -1);
        var sermon = DesignerSamples.Sermon();
        sermon = songs.Save(sermon);

        Assert.Equal(SlideCanvas.ForRatio(1.5), DesignShapeQuestion.For(sermon, songs, prompt));
        Assert.Contains("diseñar este sermón?", prompt.Questions[0].Message);
        Assert.Null(songs.Get(sermon.Id)!.DesignOnScreenShape);

        // So the next time it is asked again, and then it is kept.
        prompt.Answer = 0;
        Assert.Equal(SlideCanvas.ForRatio(1.5), DesignShapeQuestion.For(sermon, songs, prompt));
        Assert.Equal(2, prompt.Questions.Count);
        Assert.True(songs.Get(sermon.Id)!.DesignOnScreenShape);
    }

    [AvaloniaFact]
    public void On_a_16_9_screen_nothing_is_ever_asked_whatever_was_kept()
    {
        var songs = Library();
        var prompt = new Asked();
        foreach (var kept in new bool?[] { null, true, false })
        {
            var song = DesignerSamples.Song();
            song.DesignOnScreenShape = kept;
            Assert.Equal(SlideCanvas.Design, DesignShapeQuestion.For(song, songs, prompt));
            Assert.Equal(kept, song.DesignOnScreenShape);
        }

        Assert.Equal(SlideCanvas.Design, DesignShapeQuestion.Each(prompt, "{0}"));
        Assert.Empty(prompt.Questions);
    }

    /// <summary>The shape of the stage or of the stream has nothing to do with it: the congregation's screen rules.</summary>
    [AvaloniaFact]
    public void With_two_outputs_of_different_shapes_the_main_one_rules()
    {
        var prompt = new Asked();
        try
        {
            OutputCanvas.Stage.SetRatio(4d / 3);
            OutputCanvas.Broadcast.SetRatio(9d / 16);
            Assert.Equal(SlideCanvas.Design, DesignShapeQuestion.Each(prompt, "{0}"));
            Assert.Empty(prompt.Questions);

            using var led = new Screen(2.5);
            Assert.Equal(SlideCanvas.ForRatio(2.5), DesignShapeQuestion.Each(prompt, "{0}"));
            Assert.Equal("2,5:1", prompt.Questions[0].Message);
        }
        finally
        {
            OutputCanvas.Stage.SetRatio(16d / 9);
            OutputCanvas.Broadcast.SetRatio(16d / 9);
        }
    }

    /// <summary>In the program: an LED chosen, its area taken away, no output, and an LED whose song was designed on it.</summary>
    [AvaloniaFact]
    public void The_shape_follows_the_output_chosen_and_is_16_9_with_none()
    {
        using var program = new ProgramTests.TestProgram();
        var vm = program.Services.GetRequiredService<MainViewModel>();
        var led = vm.SelectedDisplay!;
        OutputAreaSettings.Set(led.Info, new OutputArea(0, 0, 1152, 768));
        Settle();
        Assert.Equal("3:2", DesignShapes.Screen.ShapeName);
        Assert.Equal(SlideCanvas.Design, DesignShapes.CanvasFor(false));

        vm.SelectedDisplay = null;
        Assert.True(DesignShapes.Screen.IsDesign);
        // The song designed on the LED opens in 16:9, without a question, and does not forget.
        var prompt = new Asked();
        var song = new Song { DesignOnScreenShape = true };
        Assert.Equal(SlideCanvas.Design, DesignShapeQuestion.For(song, program.Services.GetRequiredService<ISongRepository>(), prompt));
        Assert.Empty(prompt.Questions);
        Assert.True(song.DesignOnScreenShape);

        vm.SelectedDisplay = led;
        Assert.Equal("3:2", DesignShapes.Screen.ShapeName);
        OutputAreaSettings.Set(led.Info, null);
        Settle();
        Assert.True(DesignShapes.Screen.IsDesign);
    }

    /// <summary>The four doors, as the program opens them: the question first, and the window in the shape answered.</summary>
    [AvaloniaFact]
    public void Every_editor_opens_in_the_shape_answered()
    {
        using var led = new Screen(1.5);
        var songs = Library();
        var prompt = new Asked();
        var fonts = SampleFonts.Two();
        var picker = new FakeColorPicker();
        var shape = SlideCanvas.ForRatio(1.5);

        var designer = new AvaloniaSongDesigner(picker, fonts, songs, prompt);
        var song = songs.Save(DesignerSamples.Song());
        WhileOpen<SongDesignerWindow>(() => designer.Edit(song, DesignerSamples.SongTheme(), 0), window =>
        {
            Assert.Equal(shape, Named<SlideView>(window, "Preview").CanvasInUse);
            Press(Bar(window).Switch);
            Assert.Equal(SlideCanvas.Design, Named<SlideView>(window, "Preview").CanvasInUse);
        });
        // Changed in the editor and closed without saving: the shape is of the editor, not of the design.
        Assert.False(songs.Get(song.Id)!.DesignOnScreenShape);
        WhileOpen<SongDesignerWindow>(() => designer.Edit(songs.Get(song.Id)!, DesignerSamples.SongTheme(), 0), window =>
            Assert.Equal(SlideCanvas.Design, Named<SlideView>(window, "Preview").CanvasInUse));
        Assert.Single(prompt.Questions);

        var request = DesignerSamples.DesignRequest();
        WhileOpen<SermonDesignWindow>(() => designer.EditSermonDesign(request), window =>
            Assert.Equal(shape, Named<SlideView>(window, "BigView").CanvasInUse));
        Assert.True(request.Song.DesignOnScreenShape);
        Assert.Contains("este sermón", prompt.Questions[1].Message);

        var (themes, settings, themeSongs) = DesignSamples.ThemeLibrary();
        var dialog = new AvaloniaThemeManagerDialog(themes, settings, themeSongs, Sample.Of<IUiDispatcher>(),
            Sample.Of<IDialogs>(), prompt, picker, fonts);
        for (var time = 0; time < 2; time++)
            WhileOpen<ThemeManagerWindow>(() => dialog.Show(), window =>
                Assert.Equal(shape, Named<SlideView>(window, "PreviewView").CanvasInUse));
        // The themes ask every time: nothing keeps their answer.
        Assert.Equal(4, prompt.Questions.Count);
        Assert.Equal("Tu pantalla no es 16:9 (es 3:2). ¿En qué forma querés diseñar los temas?", prompt.Questions[3].Message);

        var plates = new AvaloniaNamePlateDesigner(picker, fonts, new HandTimers(), Sample.Of<IUiDispatcher>(), prompt);
        prompt.Answer = 1;
        WhileOpen<NamePlateDesignerWindow>(() => plates.Design(DesignerSamples.Plate()), window =>
        {
            Assert.Equal(SlideCanvas.Design, Named<SlideView>(window, "Preview").CanvasInUse);
            Assert.Equal("Diseñando en 16:9 · tu pantalla es 3:2", Bar(window).Says);
        });
        Assert.EndsWith("diseñar las placas?", prompt.Questions[4].Message);
    }

    /// <summary>Runs what opens a window and waits for it; looks at the window and closes it.</summary>
    private static void WhileOpen<T>(Action open, Action<T> look) where T : Window
    {
        Exception? failed = null;
        var seen = false;
        using var listening = Window.WindowOpenedEvent.AddClassHandler<T>((window, _) => Dispatcher.UIThread.Post(() =>
        {
            try
            {
                Settle();
                look(window);
                seen = true;
            }
            catch (Exception ex)
            {
                failed = ex;
            }
            finally
            {
                window.Close();
            }
        }, DispatcherPriority.Background));
        open();
        if (failed is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(failed);
        Assert.True(seen);
    }

    // ── Los cinco editores ───────────────────────────────────────

    internal static SongDesignerWindow SongEditor(Song song, SlideCanvas? canvas = null, Action<bool>? keep = null, int slide = 1) =>
        new(new SongDesignerViewModel(song, song.IsSermon ? DesignerSamples.SermonTheme() : DesignerSamples.SongTheme(),
            new FakeColorPicker(), SampleFonts.Two()), slide, canvas, keep);

    internal static SermonDesignWindow SermonEditor(SlideCanvas? canvas = null, Action<bool>? keep = null) =>
        new(new SermonDesignEditor(DesignerSamples.DesignRequest(), SermonDesignWindow.ColorOf),
            ["Arial", "Segoe UI"], new FakeColorPicker(), canvas: canvas, keepShape: keep);

    internal static (ThemeManagerWindow Window, ThemeManagerViewModel Vm) Themes(SlideCanvas? canvas = null, Action<bool>? keep = null)
    {
        var (themes, settings, songs) = DesignSamples.ThemeLibrary();
        var vm = new ThemeManagerViewModel(themes, settings, songs, Sample.Of<IUiDispatcher>(), Sample.Of<IDialogs>(),
            Sample.Of<ITextPrompt>(), new FakeColorPicker(), null);
        return (new ThemeManagerWindow(vm, SampleFonts.Two(), canvas, keep), vm);
    }

    internal static NamePlateDesignerWindow Plates(SlideCanvas? canvas = null) =>
        new(DesignerSamples.PlateDesigner(SampleFonts.Two()), canvas);

    internal static LookGalleryWindow Gallery(SlideCanvas canvas) => new(DesignerSamples.GalleryRequest(canvas));

    private static (string Name, Func<Window> Make, string BigView)[] Editors(SlideCanvas canvas) =>
    [
        ("cancion", () => SongEditor(DesignerSamples.SongWithElements(), canvas), "Preview"),
        ("sermon", () => SermonEditor(canvas), "BigView"),
        ("temas", () => Themes(canvas).Window, "PreviewView"),
        ("placas", () => Plates(canvas), "Preview"),
        ("galeria", () => Gallery(canvas), "BigView"),
    ];

    [AvaloniaTheory]
    [MemberData(nameof(Others))]
    public void The_five_draw_everything_in_the_shape_and_say_it(double ratio, string name)
    {
        using var screen = new Screen(ratio);
        var canvas = DesignShapes.Screen;
        foreach (var (editor, make, big) in Editors(canvas))
        {
            var window = make();
            window.Show();
            Settle();

            Assert.Equal(canvas, Named<SlideView>(window, big).CanvasInUse);
            foreach (var view in window.GetVisualDescendants().OfType<SlideView>().Where(v => v.IsEffectivelyVisible))
            {
                Assert.True(canvas == view.CanvasInUse, $"{editor}: {view.Name} {view.CanvasInUse}");
                Assert.True(Math.Abs(view.Bounds.Width / view.Bounds.Height / ratio - 1) < 0.06, $"{editor}: {view.Name} {view.Bounds.Size}");
            }

            foreach (var thumb in window.GetVisualDescendants().OfType<SlideThumbnail>().Where(v => v.IsEffectivelyVisible))
            {
                Assert.True(canvas == thumb.CanvasShape, $"{editor}: {thumb.Name}");
                Assert.True(Math.Abs(thumb.Layers.Width / thumb.Layers.Height / ratio - 1) < 0.01, $"{editor}: {thumb.Layers.Bounds}");
                Assert.True(Math.Abs(thumb.Bounds.Width / thumb.Bounds.Height / ratio - 1) < 0.06, $"{editor}: {thumb.Name} {thumb.Bounds.Size}");
            }

            Assert.True(Bar(window).IsEffectivelyVisible);
            Assert.Equal(editor == "galeria" ? $"Se muestra en la forma de tu pantalla ({name})"
                : $"Diseñando en la forma de tu pantalla ({name})", Bar(window).Says);
            Assert.Equal(editor != "galeria", Bar(window).Switch.IsVisible);
            Assert.Equal("Cambiar a 16:9", Bar(window).Switch.Content);
            window.Close();
        }
    }

    /// <summary>With a 16:9 screen there is no bar, and each editor is drawn pixel by pixel as without any of this.</summary>
    [AvaloniaFact]
    public void On_a_16_9_screen_nothing_changes()
    {
        foreach (var (editor, make, big) in Editors(DesignShapes.Screen))
        {
            var window = make();
            window.Show();
            Settle();
            Assert.False(Bar(window).IsVisible, editor);
            Assert.Equal(SlideCanvas.Design, Named<SlideView>(window, big).CanvasInUse);
            Assert.All(window.GetVisualDescendants().OfType<SlideThumbnail>(), t => Assert.Equal(1920, t.Layers.Width));
            window.Close();
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(Others))]
    public void Changing_the_shape_and_back_moves_nothing_and_is_kept_each_time(double ratio, string name)
    {
        using var screen = new Screen(ratio);
        var kept = new List<bool>();
        var song = DesignerSamples.SongWithElements();
        var before = song.Sections.Select(s => s.StyleJson).ToList();
        var window = SongEditor(song, DesignShapes.Screen, kept.Add);
        window.Show();
        Settle();
        var vm = window.ViewModel;
        var designs = Enumerable.Range(0, vm.SlideCount).Select(vm.BuildSlide).ToList();
        var fields = Fields(window);
        var here = Place(window);

        Press(Bar(window).Switch);
        Assert.Equal($"Diseñando en 16:9 · tu pantalla es {name}", Bar(window).Says);
        Assert.Equal($"Cambiar a {name}", Bar(window).Switch.Content);
        Assert.Equal((960d, 540d), (Named<Grid>(window, "CanvasRoot").Width, Named<Grid>(window, "CanvasRoot").Height));
        Assert.Equal(fields, Fields(window));
        Assert.NotEqual(here, Place(window));
        Press(Bar(window).Switch);
        Assert.Equal(DesignShapes.Screen, Named<SlideView>(window, "Preview").CanvasInUse);
        Assert.Equal(here, Place(window));
        Assert.Equal([false, true], kept);
        Assert.Equal(designs.Select(d => d.Override), Enumerable.Range(0, vm.SlideCount).Select(i => vm.BuildSlide(i).Override));

        // And saved without touching anything, each slide has what it had.
        Press(Named<Button>(window, "SaveButton"));
        Assert.Equal(before, song.Sections.Select(s => s.StyleJson));
    }

    private static double[] Fields(Window window) =>
        [.. new[] { "BoxXField", "BoxYField", "BoxWField", "BoxHField", "BoxPercentField" }.Select(f => Named<NumericField>(window, f).Value)];

    private static Rect Place(Window window)
    {
        var box = Named<Border>(window, "BoxBorder");
        return new Rect(Canvas.GetLeft(box), Canvas.GetTop(box), box.Width, box.Height);
    }

    /// <summary>With the mouse on an LED: the box goes where it is let go, and it is kept over 1920×1080.</summary>
    [AvaloniaTheory]
    [MemberData(nameof(Others))]
    public void A_box_dragged_and_pulled_on_the_canvas_is_kept_over_1920x1080(double ratio, string name)
    {
        using var screen = new Screen(ratio);
        var canvas = DesignShapes.Screen;
        var song = DesignerSamples.Song();
        var window = SongEditor(song, canvas);
        window.Show();
        Settle();
        var vm = window.ViewModel;
        Named<ComboBox>(window, "BoxPicker").SelectedIndex = 1;
        Settle();
        var start = vm.OverrideOf(1)!.TextBoxes[0];

        var overlay = Named<Canvas>(window, "Overlay");
        Point On(double x, double y)
        {
            var p = canvas.Place(x, y, 0, 0);
            return overlay.TranslatePoint(new Point(p.X / 2, p.Y / 2), window)!.Value;
        }

        var (cx, cy) = (start.X + start.Width / 2, start.Y + start.Height / 2);
        window.MouseDown(On(cx, cy), MouseButton.Left);
        window.MouseMove(On(cx + 40, cy + 120));

        // The shape changes with the button still down: the box stays where it was, on its slide.
        Press(Bar(window).Switch);
        window.MouseMove(On(5, 5));
        window.MouseUp(On(5, 5), MouseButton.Left);
        Settle();
        var moved = vm.OverrideOf(1)!.TextBoxes[0];
        Assert.InRange(moved.X, start.X + 37, start.X + 43);
        Assert.InRange(moved.Y, start.Y + 117, start.Y + 123);
        Assert.Equal((start.Width, start.Height), (moved.Width, moved.Height));

        Press(Bar(window).Switch);
        var corner = On(moved.X + moved.Width, moved.Y + moved.Height);
        window.MouseDown(corner, MouseButton.Left);
        window.MouseMove(On(moved.X + moved.Width - 100, moved.Y + moved.Height + 60));
        window.MouseUp(On(moved.X + moved.Width - 100, moved.Y + moved.Height + 60), MouseButton.Left);
        Settle();
        var pulled = vm.OverrideOf(1)!.TextBoxes[0];
        Assert.True(Math.Abs(pulled.Width - (moved.Width - 100)) <= 4 && Math.Abs(pulled.Height - (moved.Height + 60)) <= 4,
            $"{name}: {moved.Width}x{moved.Height} -> {pulled.Width}x{pulled.Height}");
        window.Close();
    }

    /// <summary>What was being written goes to its box, whether by the canvas or by a number, before the shape changes.</summary>
    [AvaloniaFact]
    public void Changing_the_shape_while_writing_keeps_what_was_written()
    {
        using var screen = new Screen(1.5);
        var window = SongEditor(DesignerSamples.Song(), DesignShapes.Screen);
        window.Show();
        Settle();
        var vm = window.ViewModel;
        Named<ComboBox>(window, "BoxPicker").SelectedIndex = 1;
        Settle();
        var box = Place(window).Center;
        var at = Named<Canvas>(window, "Overlay").TranslatePoint(box, window)!.Value;
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Settle();
        var editor = Named<TextBox>(window, "InlineEditor");
        Assert.True(editor.IsVisible);
        editor.Text = "Otra referencia";

        var button = Bar(window).Switch;
        var click = button.TranslatePoint(button.Bounds.WithX(0).WithY(0).Center, window)!.Value;
        window.MouseDown(click, MouseButton.Left);
        window.MouseUp(click, MouseButton.Left);
        Settle();

        Assert.Equal(SlideCanvas.Design, Named<SlideView>(window, "Preview").CanvasInUse);
        Assert.False(editor.IsVisible);
        Assert.Equal("Otra referencia", vm.OverrideOf(1)!.TextBoxes[0].Text);
        window.Close();
    }

    /// <summary>«✏ Retocar» opens another editor with the same bar: the designer takes the shape left there.</summary>
    [AvaloniaFact]
    public void The_designer_takes_the_shape_changed_in_the_editor_it_opened()
    {
        using var screen = new Screen(1.5);
        var song = DesignerSamples.Song();
        song.DesignOnScreenShape = true;
        var look = new SermonLook
        {
            Choices = _ => [], ChooseLook = _ => null,
            EditTheme = _ =>
            {
                song.DesignOnScreenShape = false;
                return DesignerSamples.SongTheme();
            },
        };
        var vm = new SongDesignerViewModel(song, DesignerSamples.SongTheme(), new FakeColorPicker(), SampleFonts.Two(), look);
        var window = new SongDesignerWindow(vm, 1, DesignShapes.Screen);
        window.Show();
        Settle();

        Press(Named<Button>(window, "RetouchButton"));

        Assert.Equal(SlideCanvas.Design, Named<SlideView>(window, "Preview").CanvasInUse);
        Assert.Equal("Diseñando en 16:9 · tu pantalla es 3:2", Bar(window).Says);
        window.Close();
    }

    [AvaloniaTheory]
    [MemberData(nameof(Others))]
    public void The_box_of_a_theme_is_kept_over_1920x1080(double ratio, string name)
    {
        using var screen = new Screen(ratio);
        var kept = new List<bool>();
        var (window, vm) = Themes(DesignShapes.Screen, kept.Add);
        window.Show();
        Settle();
        var before = (vm.BoxX, vm.BoxY, vm.BoxWidth, vm.BoxHeight);
        var place = Place(window);
        var expected = DesignShapes.Screen.Place(before.BoxX, before.BoxY, before.BoxWidth, before.BoxHeight);
        Assert.Equal(expected.X / 2, place.X, 3);
        Assert.Equal(expected.Height / 2, place.Height, 3);

        Press(Bar(window).Switch);
        Press(Bar(window).Switch);
        Assert.Equal(place, Place(window));
        Assert.Equal(before, (vm.BoxX, vm.BoxY, vm.BoxWidth, vm.BoxHeight));
        Assert.False(vm.IsDirty, name);
        Assert.Equal([false, true], kept);

        Named<Border>(window, "BoxBorder").Focus();
        window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
        Assert.Equal(Math.Round((place.X - Math.Min(4, place.X)) / (DesignShapes.Screen.ScaleX / 2)), vm.BoxX);
        vm.RevertChangesCommand.Execute(null);
        window.Close();
    }

    [AvaloniaFact]
    public void The_sermon_design_and_the_plates_change_shape_too()
    {
        using var screen = new Screen(9d / 16);
        var kept = new List<bool>();
        var sermon = SermonEditor(DesignShapes.Screen, kept.Add);
        sermon.Show();
        Settle();
        var boxes = Named<Canvas>(sermon, "BoxesCanvas");
        var tall = boxes.Children.OfType<Avalonia.Controls.Shapes.Rectangle>().Select(r => (Canvas.GetTop(r), r.Height)).ToList();
        Assert.Equal((1080d, 1920d), (boxes.Width, boxes.Height));

        Press(Bar(sermon).Switch);
        Assert.Equal((1920d, 1080d), (boxes.Width, boxes.Height));
        Assert.Equal(16d / 9, Named<AspectFitBox>(sermon, "BigBox").AspectRatio, 6);
        Assert.Equal(1920, Named<SlideThumbnail>(sermon, "VerseThumb").Layers.Width);
        foreach (var (now, then) in boxes.Children.OfType<Avalonia.Controls.Shapes.Rectangle>().Zip(tall))
        {
            Assert.Equal(then.Item1 * 1080 / 1920, Canvas.GetTop(now), 3);
            Assert.Equal(then.Height * 1080 / 1920, now.Height, 3);
        }

        Assert.Equal([false], kept);
        sermon.Close();

        var plates = Plates(DesignShapes.Screen);
        plates.Show();
        Settle();
        Press(Bar(plates).Switch);
        Assert.Equal(16d / 9, Named<AspectFitBox>(plates, "PreviewBox").AspectRatio, 6);
        Press(Bar(plates).Switch);
        Assert.Equal(DesignShapes.Screen, Named<SlideView>(plates, "Preview").CanvasInUse);
        plates.Close();
    }

    // ── Lo proyectado contra el lienzo ───────────────────────────

    public static TheoryData<double> Every => [16d / 9, 1152d / 768, 9d / 16, 2.5];

    /// <summary>A slide with a picture, shapes, a card and a QR code: the canvas of the designer and the screen, point by point.</summary>
    [AvaloniaTheory]
    [MemberData(nameof(Every))]
    public void The_screen_shows_what_the_canvas_shows(double ratio)
    {
        using var screen = new Screen(ratio);
        var song = DesignerSamples.SongWithElements();
        var over = song.Sections[1].GetOverride()!;
        song.Sections[1].SetOverride(over with
        {
            Boxes = [.. over.TextBoxes, new SlideTextBox("https://ecclesiacast.org", 60, 640, 400, 400) { Qr = true }],
        });
        var canvas = DesignShapes.Screen;
        var window = SongEditor(song, canvas);
        (window.Width, window.Height) = (2000, 1300);
        window.Show();
        Settle();
        Named<LayoutTransformControl>(window, "ZoomBox").LayoutTransform = null; // at 100 %, point by point
        Settle();
        Named<Canvas>(window, "Overlay").Opacity = 0;

        var shown = new Window
        {
            Width = canvas.Width / 2, Height = canvas.Height / 2,
            Content = new ProjectedView { Slide = window.ViewModel.BuildSlide(1), State = OutputState.Content },
        };
        shown.Show();
        Settle();
        using var one = window.CaptureRenderedFrame()!;
        using var other = shown.CaptureRenderedFrame()!;
        var root = Named<Grid>(window, "CanvasRoot");
        int points = 0, different = 0;
        for (var y = 7d; y < root.Height; y += 11)
            for (var x = 7d; x < root.Width; x += 11)
            {
                var (a, b) = (Pixel(one, root.TranslatePoint(new Point(x, y), window)!.Value), Pixel(other, new Point(x, y)));
                points++;
                if (Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) > 60)
                    different++;
            }

        Assert.True(different <= points * 0.005, $"{different} de {points}");

        // And the code is read from what is projected.
        Assert.Equal("https://ecclesiacast.org", QrReader.Read(other).Text);
        window.Close();
        shown.Close();
    }

    /// <summary>
    /// The sermon's design, the themes, the plates and the gallery, each against the same slide
    /// projected at the size it has there; and the small ones, against the big one.
    /// </summary>
    [AvaloniaTheory]
    [MemberData(nameof(Every))]
    public void The_other_editors_show_what_is_projected_too(double ratio)
    {
        using var screen = new Screen(ratio);
        var canvas = DesignShapes.Screen;
        foreach (var (editor, make, big) in Editors(canvas).Skip(1))
        {
            var window = make();
            window.Show();
            Settle();
            foreach (var over in new[] { "BoxesCanvas", "BoxBorder" })
                if (window.FindControl<Control>(over) is { } drawn)
                    drawn.Opacity = 0;

            var view = Named<SlideView>(window, big);
            Compare(editor, view, view.Slide, view.NamePlate, 0.025); // the edges of the letters, half a pixel away
            foreach (var thumb in window.GetVisualDescendants().OfType<SlideThumbnail>()
                         .Where(t => t.IsEffectivelyVisible && t.Slide?.Theme is { BackgroundColor: not null }).Take(3))
                Compare($"{editor}, tarjeta", thumb, thumb.Slide, null, 0.06);
            window.Close();

            void Compare(string where, Control shownThere, SlideContent? slide, NamePlate? plate, double most)
            {
                var from = shownThere.TranslatePoint(default, window)!.Value;
                var to = shownThere.TranslatePoint(new Point(shownThere.Bounds.Width, shownThere.Bounds.Height), window)!.Value;
                var projected = new Window
                {
                    Width = Math.Round(to.X - from.X), Height = Math.Round(to.Y - from.Y),
                    Content = new ProjectedView { Slide = slide, NamePlate = plate, State = OutputState.Content },
                };
                projected.Show();
                Settle();
                using var one = window.CaptureRenderedFrame()!;
                using var other = projected.CaptureRenderedFrame()!;
                int points = 0, different = 0;
                var colours = new HashSet<Avalonia.Media.Color>();
                for (var y = 3d; y < projected.Height - 3; y += 5)
                    for (var x = 3d; x < projected.Width - 3; x += 5)
                    {
                        var at = from + new Point(x, y);
                        if (at.X >= window.Bounds.Width || at.Y >= window.Bounds.Height)
                            continue;
                        var (a, b) = (Pixel(one, at), Pixel(other, new Point(x, y)));
                        colours.Add(b);
                        points++;
                        if (Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) > 90)
                            different++;
                    }

                projected.Close();
                Assert.True(points > 50 && colours.Count > 1, $"{where}: {points} puntos, {colours.Count} colores");
                Assert.True(different <= points * most, $"{where} {ratio:0.##}: {different} de {points}");
            }
        }
    }

    private static Avalonia.Media.Color Pixel(WriteableBitmap frame, Point at)
    {
        using var buffer = frame.Lock();
        var (x, y) = ((int)at.X, (int)at.Y);
        var value = System.Runtime.InteropServices.Marshal.ReadInt32(buffer.Address, y * buffer.RowBytes + x * 4);
        var bytes = BitConverter.GetBytes(value);
        return buffer.Format == Avalonia.Platform.PixelFormat.Rgba8888
            ? Avalonia.Media.Color.FromRgb(bytes[0], bytes[1], bytes[2])
            : Avalonia.Media.Color.FromRgb(bytes[2], bytes[1], bytes[0]);
    }

    // ── El lugar ─────────────────────────────────────────────────

    /// <summary>At 1366×768 and at the smallest size of each window, in every language, nothing goes out nor is cut.</summary>
    [AvaloniaTheory]
    [InlineData("es")]
    [InlineData("en")]
    [InlineData("it")]
    [InlineData("pt-BR")]
    [InlineData("qps-ploc")]
    public void Nothing_is_cut_with_the_bar(string language)
    {
        using var _ = new LanguageSettingsTests.InLanguage(language);
        foreach (var ratio in new[] { 1.5, 9d / 16, 2.5 })
        {
            using var screen = new Screen(ratio);
            foreach (var canvas in new[] { DesignShapes.Screen, SlideCanvas.Design })
                foreach (var (editor, make, big) in Editors(canvas))
                {
                    var window = make();
                    var room = ScreenFit.Room(1366, 728, 1);
                    foreach (var (width, height) in new[] { (Math.Min(window.Width, room.Width), Math.Min(window.Height, room.Height)), (window.MinWidth, window.MinHeight) })
                    {
                        (window.Width, window.Height) = (width, height);
                        if (!window.IsVisible)
                            window.Show();
                        Settle();
                        var where = $"{language} {editor} {DesignShapes.NameOf(canvas)} {width}x{height}";
                        BarIsWhole(window, where);
                        // The last row of buttons is still there, and the preview still shows something.
                        foreach (var button in window.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible
                                     && b.FindAncestorOfType<ScrollViewer>() is null && b.TemplatedParent is null))
                        {
                            var end = button.TranslatePoint(new Point(button.Bounds.Width, button.Bounds.Height), window)!.Value;
                            Assert.True(end.X <= window.Bounds.Width + 0.5 && end.Y <= window.Bounds.Height + 0.5, $"{where}: {button.Name} {end}");
                        }

                        var view = Named<SlideView>(window, big);
                        var size = new Rect(view.TranslatePoint(default, window)!.Value,
                            view.TranslatePoint(new Point(view.Bounds.Width, view.Bounds.Height), window)!.Value);
                        Assert.True(size.Height > 90 && size.Width > 50, $"{where}: la vista previa mide {size}");
                    }

                    window.Close();
                }
        }
    }

    private static void BarIsWhole(Window window, string where)
    {
        var bar = Bar(window);
        Assert.True(bar.IsEffectivelyVisible, where);
        var end = bar.TranslatePoint(new Point(bar.Bounds.Width, bar.Bounds.Height), window)!.Value;
        Assert.True(end.X <= window.Bounds.Width && bar.Bounds.Height < 80, $"{where}: {bar.Bounds}");
        foreach (var text in bar.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible))
        {
            Assert.True(text.TextLayout.Width <= text.Bounds.Width + 1 && text.TextLayout.Height <= text.Bounds.Height + 1,
                $"{where}: «{text.Text}» {text.TextLayout.Width}x{text.TextLayout.Height} en {text.Bounds.Size}");
        }
    }

    /// <summary>The question and the bar say what WPF's say.</summary>
    [Fact]
    public void The_texts_are_those_of_WPF()
    {
        var app = Path.Combine(TextFileTests.Root, "src", "EcclesiaCast.App");
        var question = File.ReadAllText(Path.Combine(app, "Services", "DesignShapeQuestion.cs"));
        var bar = File.ReadAllText(Path.Combine(app, "Controls", "DesignShapeBar.cs"));
        foreach (var text in new[]
                 {
                     "Forma del diseño", "Tu pantalla no es 16:9 (es {shape}). ¿En qué forma querés diseñar {what}?", "este sermón", "esta canción",
                     "Queda guardado; en el editor se puede cambiar cuando quieras.", "En la forma de tu pantalla ({shape})", "En 16:9, como siempre",
                 })
            Assert.Contains(text, question);
        foreach (var text in new[] { "\"Diseñando\" : \"Se muestra\"", "en la forma de tu pantalla (", " en 16:9 · tu pantalla es ", "Cambiar a 16:9", "Cambiar a {" })
            Assert.Contains(text, bar);
        Assert.Contains("\"los temas\"", File.ReadAllText(Path.Combine(app, "Services", "ThemeManagerDialogService.cs")));
        Assert.Contains("\"las placas\"", File.ReadAllText(Path.Combine(app, "Services", "NamePlateDesignerService.cs")));
    }
}
