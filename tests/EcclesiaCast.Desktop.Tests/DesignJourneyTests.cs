using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;
using Microsoft.Extensions.DependencyInjection;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Whole journeys of the 1.7.0 through the program put together (review of
/// batch 28ac): the parts were ported one after another over the same
/// designer, and here they meet. An LED of 3:2, the real library, the real
/// windows and what goes on the screen.
/// </summary>
[Collection("Programa")]
public sealed class DesignJourneyTests
{
    private const string Link = "https://ecclesiacast.org";

    private static readonly DisplayInfo Mac = new("Pantalla integrada", 0, 0, 2880, 1800, IsPrimary: true, Scale: 2);
    private static readonly DisplayInfo Led = new("LED", 2880, 0, 1152, 768, IsPrimary: false);

    private static T Named<T>(Window window, string name) where T : Control => window.FindControl<T>(name)!;

    private static void Press(Window window, string name) => Press(Named<Button>(window, name));

    private static void Press(Button button)
    {
        Assert.True(button.IsEffectivelyVisible && button.IsEffectivelyEnabled, $"{button.Name} {button.Content}");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        ScreenBenchTests.Settle();
    }

    /// <summary>
    /// Runs a command that opens windows and waits for them: each one that opens is
    /// handed to the next step, in order, and closed if the step left it open.
    /// </summary>
    private static void Through(Action open, params Action<Window>[] steps)
    {
        Exception? failed = null;
        var next = 0;
        using var listening = Window.WindowOpenedEvent.AddClassHandler<Window>((window, _) =>
        {
            if (window is not (ChoiceWindow or SongDesignerWindow or SongEditorWindow or ThemeManagerWindow or NamePlateDesignerWindow))
                return;
            var step = next++;
            Dispatcher.UIThread.Post(() =>
            {
                try
                {
                    ScreenBenchTests.Settle();
                    Assert.True(step < steps.Length, $"De más: {window.GetType().Name} «{window.Title}»");
                    steps[step](window);
                }
                catch (Exception ex)
                {
                    failed ??= ex;
                }
                finally
                {
                    window.Close();
                }
            }, DispatcherPriority.Background);
        });
        open();
        if (failed is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(failed);
        Assert.Equal(steps.Length, next);
    }

    /// <summary>The answer «En la forma de tu pantalla» to the question, which has to be the one opened.</summary>
    private static void InTheShapeOfTheScreen(Window window)
    {
        Assert.Equal("Forma del diseño", Assert.IsType<ChoiceWindow>(window).Title);
        Press(window.GetVisualDescendants().OfType<Button>().First(b => b.Content is string s && s.Contains("(3:2)")));
    }

    private static Action<Window> Designer(Action<SongDesignerWindow> work) => window => work(Assert.IsType<SongDesignerWindow>(window));

    private sealed class Bench : IDisposable
    {
        public Bench(params SongSection[] sections)
        {
            Program = new ProgramTests.TestProgram();
            Vm = Program.Services.GetRequiredService<MainViewModel>();
            Songs = Program.Services.GetRequiredService<ISongRepository>();
            Program.Screens.Set(Mac, Led);
            Vm.SelectedDisplay = Vm.Displays.Single(d => d.Info == Led);
            ScreenBenchTests.Settle();
            Assert.Equal("3:2", DesignShapes.Screen.ShapeName);

            Id = Songs.Save(new Song { Title = "Recorrido", Sections = [.. sections] }).Id;
            Vm.SearchText = "Recorrido";
            Vm.SelectedSong = Vm.Songs.Single();
        }

        public ProgramTests.TestProgram Program { get; }

        public MainViewModel Vm { get; }

        public ISongRepository Songs { get; }

        public int Id { get; }

        public Song Saved => Songs.Get(Id)!;

        /// <summary>The design of the slide with these words, as it is in the library.</summary>
        public SlideOverride Of(string words) => Saved.Sections.Single(s => s.Text.Contains(words)).GetOverride()!;

        public void Dispose()
        {
            Program.Dispose();
            OutputCanvas.Main.SetRatio(16d / 9);
        }
    }

    private static string Png()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ec-{Guid.NewGuid():N}.png");
        using var bitmap = new Avalonia.Media.Imaging.RenderTargetBitmap(new Avalonia.PixelSize(400, 200));
        bitmap.Save(path, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        return path;
    }

    /// <summary>
    /// A song with its own background on a slide, a picture, a code and a word
    /// that stands out, designed on the LED: saved, its lyrics edited, applied
    /// to all, reset, opened again and projected.
    /// </summary>
    [AvaloniaFact]
    public void A_song_with_everything_keeps_it_through_the_whole_journey()
    {
        using var bench = new Bench(
            new SongSection { Label = "Verso 1", Text = "Primera estrofa" },
            new SongSection { Label = "Coro", Text = "Grande es *tu amor*" },
            new SongSection { Label = "Verso 2", Text = "Segunda estrofa" });
        var vm = bench.Vm;
        var background = MediaLookup.All().First(m => m.Type is MediaType.Image or MediaType.Video);
        vm.SetSlideBackground(vm.Slides[1], background);
        Assert.Equal(background.Id, bench.Of("tu amor").BackgroundMediaId);

        // Designed: the question once, a picture, a code, both moved, and saved.
        var png = Png();
        SlideElement picture = null!;
        SlideTextBox code = null!;
        Through(() => vm.EditSongDesignCommand.Execute(vm.Slides[1]), InTheShapeOfTheScreen, Designer(window =>
        {
            Assert.Equal("3:2", Named<SlideView>(window, "Preview").CanvasInUse.ShapeName);
            var design = window.ViewModel;
            window.AskImage = () => png;
            Press(window, "AddImageButton");
            Named<Border>(window, "BoxBorder").Focus();
            window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
            picture = design.ChosenElement(1)!;
            Press(window, "AddTextButton");
            design.ChosenBoxIsACode(1, Link);
            code = design.OverrideOf(1)!.TextBoxes[0];
            Press(window, "SaveButton");
        }));
        File.Delete(png);
        Assert.True(bench.Saved.DesignOnScreenShape);
        Has(bench.Of("tu amor"));
        Assert.True(File.Exists(Path.Combine(SlideImages.Folder, picture.Image!)));

        // The lyrics: a verse before it, and the words that stand out changed.
        Through(() => vm.EditSongTextForCommand.Execute(vm.SelectedSong), window =>
        {
            var lyrics = Named<TextBox>(window, "LyricsBox");
            Assert.Contains("*tu amor*", lyrics.Text);
            lyrics.Text = "[Introducción]\nPalabras nuevas\n\n" + lyrics.Text;
            Press(window.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, "Guardar")));
        });
        Assert.Equal(["Palabras nuevas", "Primera estrofa", "Grande es *tu amor*", "Segunda estrofa"], bench.Saved.Sections.Select(s => s.Text));
        Has(bench.Of("tu amor"));
        Assert.DoesNotContain(bench.Saved.Sections, s => !s.Text.Contains("amor") && s.GetOverride() is { } o && (o.FreeElements.Count > 0 || o.TextBoxes.Count > 0));

        // Opened again, with no question: applied to all, and then reset.
        Through(() => vm.EditSongDesignCommand.Execute(vm.Slides[2]), Designer(window =>
        {
            Assert.Equal("3:2", Named<SlideView>(window, "Preview").CanvasInUse.ShapeName);
            Assert.Equal(2, Named<ListBox>(window, "SlidesList").SelectedIndex);
            Press(window, "ApplyToAllButton");
            Press(window, "ResetSlideButton");
            Press(window, "SaveButton");
        }));
        var reset = bench.Of("tu amor");
        Has(reset);
        Assert.False(reset.HasBox);
        foreach (var words in new[] { "Palabras", "Primera", "Segunda" })
        {
            var other = bench.Of(words);
            Assert.True(other.HasBox);
            Assert.Null(other.BackgroundMediaId);
            Assert.Empty(other.FreeElements);
            Assert.Empty(other.TextBoxes);
        }

        // Opened and saved without touching anything: exactly the same.
        var before = bench.Saved.Sections.Select(s => (s.Label, s.Text, s.StyleJson)).ToList();
        Through(() => vm.EditSongDesignCommand.Execute(vm.Slides[2]), Designer(window =>
        {
            Press(Named<DesignShapeBar>(window, "ShapeBar").Switch);
            Press(Named<DesignShapeBar>(window, "ShapeBar").Switch);
            Press(window, "SaveButton");
        }));
        Assert.Equal(before, bench.Saved.Sections.Select(s => (s.Label, s.Text, s.StyleJson)));

        // On the screen: its own background, the picture, the code and the word that stands out.
        vm.ProjectSlideCommand.Execute(vm.Slides[2]);
        ScreenBenchTests.Settle();
        Assert.True(vm.IsProjecting);
        Assert.Equal(background.Id, vm.Projection.Background?.Id);
        var live = vm.Projection.Slide!;
        Assert.Equal("Grande es tu amor", live.MainText);
        var stands = Assert.Single(live.Emphasis);
        Assert.Equal("tu amor", live.MainText.Substring(stands.Start, stands.Length));
        Has(live.Override!);
        var shown = new Window { Width = 1152, Height = 768, Content = new ProjectedView { Slide = live, State = OutputState.Content } };
        shown.Show();
        ScreenBenchTests.Settle();
        using (var frame = shown.CaptureRenderedFrame()!)
            Assert.Equal(Link, QrReader.Read(frame).Text);
        shown.Close();

        // The next one, without a background of its own, does not keep it.
        vm.ProjectSlideCommand.Execute(vm.Slides[3]);
        ScreenBenchTests.Settle();
        Assert.NotEqual(background.Id, vm.Projection.Background?.Id);

        void Has(SlideOverride over)
        {
            Assert.Equal(background.Id, over.BackgroundMediaId);
            Assert.Equal(picture, Assert.Single(over.FreeElements));
            Assert.Equal(code, Assert.Single(over.TextBoxes));
        }
    }

    /// <summary>
    /// The LED unplugged with the designer open: nothing jumps, what is being
    /// designed is saved in its place, and plugged again it opens as before.
    /// </summary>
    [AvaloniaFact]
    public void Unplugging_the_screen_with_the_designer_open_changes_nothing_of_the_design()
    {
        using var bench = new Bench(new SongSection { Label = "Verso 1", Text = "Uno" }, new SongSection { Label = "Coro", Text = "Dos" });
        var (vm, screens) = (bench.Vm, bench.Program.Screens);
        (double X, double Y, double W, double H) place = default;

        Through(() => vm.EditSongDesignCommand.Execute(vm.Slides[0]), InTheShapeOfTheScreen, Designer(window =>
        {
            Press(window, "AddTextButton");
            var box = Named<Border>(window, "BoxBorder");
            var here = (Canvas.GetLeft(box), Canvas.GetTop(box), box.Width, box.Height);
            var before = window.ViewModel.OverrideOf(0)!.TextBoxes[0];

            screens.Set(Mac);
            ScreenBenchTests.Settle();
            Assert.True(DesignShapes.Screen.IsDesign);
            Assert.True(window.IsVisible);
            Assert.Equal("3:2", Named<SlideView>(window, "Preview").CanvasInUse.ShapeName);
            Assert.Equal(here, (Canvas.GetLeft(box), Canvas.GetTop(box), box.Width, box.Height));

            box.Focus();
            window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            var moved = window.ViewModel.OverrideOf(0)!.TextBoxes[0];
            Assert.Equal((before.X, before.Y + 8, before.Width, before.Height), (moved.X, moved.Y, moved.Width, moved.Height));
            place = (moved.X, moved.Y, moved.Width, moved.Height);
            Press(window, "SaveButton");
        }));

        var saved = bench.Of("Uno").TextBoxes[0];
        Assert.Equal(place, (saved.X, saved.Y, saved.Width, saved.Height));
        Assert.True(bench.Saved.DesignOnScreenShape);

        // With no screen there is nothing to ask nor a bar; with it back, the shape chosen.
        Through(() => vm.EditSongDesignCommand.Execute(vm.Slides[0]), Designer(window =>
        {
            Assert.False(Named<DesignShapeBar>(window, "ShapeBar").IsVisible);
            Assert.Equal(SlideCanvas.Design, Named<SlideView>(window, "Preview").CanvasInUse);
        }));
        screens.Set(Mac, Led);
        ScreenBenchTests.Settle();
        Through(() => vm.EditSongDesignCommand.Execute(vm.Slides[0]), Designer(window =>
            Assert.Equal("3:2", Named<SlideView>(window, "Preview").CanvasInUse.ShapeName)));
    }

    /// <summary>
    /// The bar pressed after the screen is gone: the button still offers the
    /// shape of before. Whichever it was, the editor goes on in 16:9, without a bar.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_bar_still_answers_after_the_screen_is_gone(bool onScreenShape)
    {
        var windows = new List<Window>();
        var kept = new List<bool>();
        using (var led = new DesignShapeWindowTests.Screen(1.5))
        {
            var canvas = DesignShapes.CanvasFor(onScreenShape);
            windows.Add(DesignShapeWindowTests.SongEditor(DesignerSamples.SongWithElements(), canvas, kept.Add));
            windows.Add(DesignShapeWindowTests.SermonEditor(canvas, kept.Add));
            windows.Add(DesignShapeWindowTests.Themes(canvas, kept.Add).Window);
            windows.Add(DesignShapeWindowTests.Plates(canvas));
            foreach (var window in windows)
                window.Show();
            ScreenBenchTests.Settle();
        }

        foreach (var window in windows)
        {
            var bar = Named<DesignShapeBar>(window, "ShapeBar");
            Assert.True(bar.IsVisible);
            Press(bar.Switch);
            Assert.False(bar.IsVisible);
            Assert.All(window.GetVisualDescendants().OfType<SlideView>(), v => Assert.Equal(SlideCanvas.Design, v.CanvasInUse));
            window.Close();
        }

        // Going back to the shape of a screen that is not there is not a choice of 16:9.
        Assert.Equal([!onScreenShape, !onScreenShape, !onScreenShape], kept);
    }

    /// <summary>A sermon: an announcement with its code, a picture on it, another design from the gallery and back, reset and saved.</summary>
    [AvaloniaFact]
    public void A_sermon_with_a_code_and_a_picture_keeps_them_when_its_design_changes()
    {
        var sermon = DesignerSamples.Sermon();
        var theme = DesignerSamples.SermonTheme();
        var vm = new SongDesignerViewModel(sermon, theme, new FakeColorPicker(), SampleFonts.Two()) { Canvas = SlideCanvas.ForRatio(1.5) };
        var at = vm.InsertQrAnnouncement(0, new QrAnnouncementAnswer("Seguinos", "En las redes", Link));
        vm.SelectSlide(at);
        vm.AddElement(at, SlideElement.Picture("logo.png", 300, 200));
        vm.ResetSlide(at);
        vm.ApplyToAll(at);
        vm.Save();

        var over = sermon.Sections[at].GetOverride()!;
        Assert.Equal(Link, Assert.Single(over.TextBoxes, b => b.Qr).Text);
        Assert.Equal("logo.png", Assert.Single(over.FreeElements).Image);
        Assert.All(sermon.Sections.Where((_, i) => i != at), s => Assert.DoesNotContain(s.GetOverride()?.TextBoxes ?? [], b => b.Qr));
    }
}

internal static class DesignJourneyExtensions
{
    /// <summary>Turns the chosen box into a code: in a song it comes with a saved arrangement.</summary>
    public static void ChosenBoxIsACode(this SongDesignerViewModel vm, int slide, string link)
    {
        var over = vm.OverrideOf(slide)!;
        var box = over.TextBoxes[vm.SelectedBox] with { Text = link, Qr = true, X = 100, Y = 600, Width = 400, Height = 400 };
        vm.RemoveTextBox(slide); // or the words of the box would stay beside the code
        vm.ApplyLayout(slide, new SlideLayout("Con código", over with { Boxes = [box] }));
    }
}
