using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>Pictures, shapes and saved arrangements in the designer's window, with the mouse and the keys (batch 28ab).</summary>
public sealed class SongDesignerElementsWindowTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("ec-elementos").FullName;
    private readonly string _folderBefore = SlideImages.Folder;
    private readonly INotices? _noticesBefore = PlatformServices.Notices;
    private readonly Answers _notices = new();
    private readonly FakeColorPicker _picker = new();

    public SongDesignerElementsWindowTests()
    {
        SlideImages.Folder = System.IO.Path.Combine(_folder, "imagenes");
        PlatformServices.Notices = _notices;
        OwnSlideLayoutSettings.Load(new MemorySettings());
    }

    public void Dispose()
    {
        SlideImages.Folder = _folderBefore;
        PlatformServices.Notices = _noticesBefore;
        OwnSlideLayoutSettings.Load(new MemorySettings());
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>Writes down what is asked and presses the button with the text given (null: closes the question).</summary>
    private sealed class Answers : INotices
    {
        public List<string> Messages { get; } = [];

        public string? Press { get; set; }

        public int Ask(string message, string? title, NoticeKind kind, IReadOnlyList<string> buttons,
            int defaultIndex, int cancelIndex, bool destructive)
        {
            Messages.Add(message);
            if (Press is null)
                return cancelIndex;
            Assert.Contains(Press, buttons);
            return buttons.ToList().IndexOf(Press);
        }
    }

    private sealed record Bench(SongDesignerWindow Window, SongDesignerViewModel Vm, Song Song)
    {
        public T Get<T>(string name) where T : Control => Window.FindControl<T>(name)!;

        public SlideElement Element => Vm.ChosenElement(At)!;

        public int At => Get<ListBox>("SlidesList").SelectedIndex;

        public void Press(string name)
        {
            var button = Get<Button>(name);
            Assert.True(button.IsEffectivelyEnabled && button.IsEffectivelyVisible, name);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            ScreenBenchTests.Settle();
        }

        public void Shape(int row)
        {
            Window.ShapeRows()[row].Click!();
            ScreenBenchTests.Settle();
        }

        public void Choose(int box)
        {
            Get<ComboBox>("BoxPicker").SelectedIndex = box;
            ScreenBenchTests.Settle();
        }

        /// <summary>A point of the slide (1920×1080) on the window.</summary>
        public Point On(double x, double y) => Get<Canvas>("Overlay").TranslatePoint(new Point(x / 2, y / 2), Window)!.Value;
    }

    private Bench Open(bool sermon = false, Song? song = null)
    {
        song ??= sermon ? DesignerSamples.Sermon() : DesignerSamples.Song();
        var vm = new SongDesignerViewModel(song,
            sermon ? DesignerSamples.SermonTheme() : DesignerSamples.SongTheme(), _picker, SampleFonts.Two());
        var window = new SongDesignerWindow(vm, 0) { PictureInUse = _ => false };
        window.Show();
        ScreenBenchTests.Settle();
        return new Bench(window, vm, song);
    }

    private string Png(int width, int height, IBrush? fill = null)
    {
        var path = System.IO.Path.Combine(_folder, $"{width}x{height}.png");
        using var bitmap = new RenderTargetBitmap(new PixelSize(width, height));
        var half = new Rectangle { Width = width / 2, Height = height, Fill = fill ?? Brushes.Lime };
        half.Measure(new Size(width, height));
        half.Arrange(new Rect(0, 0, width / 2, height));
        bitmap.Render(half); // the other half stays transparent
        bitmap.Save(path, PngBitmapEncoderOptions.Default);
        return path;
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Every_shape_is_added_chosen_and_shows_its_own_settings(bool sermon)
    {
        var b = Open(sermon);
        Assert.False(b.Get<RadioButton>("ElementSectionPill").IsVisible);
        var before = b.Get<ComboBox>("BoxPicker").Items.Count;
        Assert.Equal(["Rectángulo", "Rectángulo redondeado", "Círculo", "Línea"], b.Window.ShapeRows().Select(r => r.Header));

        for (var i = 0; i < 4; i++)
        {
            b.Shape(i);
            Assert.Equal(b.Window.ShapeRows()[i].Header, b.Get<ComboBox>("BoxPicker").SelectedItem);
            Assert.True(b.Get<RadioButton>("ElementSectionPill").IsChecked);
            Assert.False(b.Get<RadioButton>("TextSectionPill").IsEnabled);
            Assert.True(b.Get<Control>("ShapeColorPanel").IsVisible);
            Assert.Equal(i == 1, b.Get<Control>("CornerPanel").IsVisible);
            Assert.Equal(i == 3, b.Get<Control>("ThicknessPanel").IsVisible);
            Assert.False(b.Get<Control>("CardPanel").IsVisible);
            Assert.Equal(i != 3, b.Get<CheckBox>("BehindCheck").IsChecked);
            Assert.False(b.Get<Control>("MarksPanel").IsEnabled);
        }

        Assert.Equal(before + 4, b.Get<ComboBox>("BoxPicker").Items.Count);
        b.Choose(0);
        Assert.False(b.Get<RadioButton>("ElementSectionPill").IsVisible);
        Assert.True(b.Get<RadioButton>("TextSectionPill").IsChecked);
        Assert.True(b.Get<Control>("SizeField").IsEnabled);
        b.Window.Close();
    }

    [AvaloniaFact]
    public void The_buttons_open_their_menus()
    {
        var b = Open();
        var opened = new List<ContextMenu>();
        using var watch = ContextMenu.OpenedEvent.AddClassHandler<ContextMenu>((menu, _) => opened.Add(menu));
        foreach (var (name, first) in new[] { ("AddShapeButton", "Rectángulo"), ("LayoutsButton", "Todavía no guardaste ninguno") })
        {
            b.Press(name);
            Assert.Equal(first, Assert.IsType<MenuItem>(opened[^1].Items[0]).Header as string);
            opened[^1].Close();
            ScreenBenchTests.Settle();
        }

        Assert.Equal(2, opened.Count);
        b.Window.Close();
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_picture_is_copied_drawn_with_its_transparency_and_still_there_after_saving(bool sermon)
    {
        var b = Open(sermon);
        var file = Png(400, 200);
        b.Window.AskImage = () => file;
        b.Press("AddImageButton");
        File.Delete(file);

        var element = b.Element;
        Assert.Equal((760, 440, 400, 200), (element.X, element.Y, element.Width, element.Height));
        Assert.NotNull(SlideImages.PathOf(element.Image));
        Assert.False(b.Get<Control>("ShapeColorPanel").IsVisible);

        b.Get<CheckBox>("BehindCheck").IsChecked = false;
        b.Choose(0);
        using (var frame = b.Window.CaptureRenderedFrame()!)
        {
            Assert.True(IsLime(PixelAt(frame, b.On(800, 600))));
            Assert.False(IsLime(PixelAt(frame, b.On(1130, 600))));
        }

        b.Press("SaveButton");
        Assert.Equal(b.Song.Sections[0].GetOverride()!.FreeElements, [b.Vm.OverrideOf(0)!.FreeElements[0]]);

        // Opened again with the file gone from the disk: the slide opens, and the picture can still be taken off.
        File.Delete(SlideImages.PathOf(element.Image)!);
        var again = Open(sermon, b.Song);
        again.Choose(again.Get<ComboBox>("BoxPicker").Items.Count - 1);
        Assert.Equal(element.Image, again.Element.Image);
        again.Press("RemoveBoxButton");
        Assert.Empty(again.Vm.OverrideOf(0)!.FreeElements);
        again.Window.Close();
    }

    /// <summary>Under the light tint of the chosen box too.</summary>
    private static bool IsLime(Color c) => c is { G: > 250, R: < 30, B: < 30 };

    private static Color PixelAt(WriteableBitmap frame, Point at)
    {
        using var pixels = frame.Lock();
        var offset = (int)at.Y * pixels.RowBytes + (int)at.X * 4;
        var raw = new byte[4];
        System.Runtime.InteropServices.Marshal.Copy(pixels.Address + offset, raw, 0, 4);
        return pixels.Format == Avalonia.Platform.PixelFormat.Bgra8888
            ? Color.FromRgb(raw[2], raw[1], raw[0])
            : Color.FromRgb(raw[0], raw[1], raw[2]);
    }

    [AvaloniaFact]
    public void A_damaged_or_missing_file_says_so_adds_nothing_and_leaves_no_copy()
    {
        var b = Open();
        var broken = System.IO.Path.Combine(_folder, "rota.png");
        File.WriteAllBytes(broken, [1, 2, 3, 4]);
        b.Window.AskImage = () => broken;
        b.Press("AddImageButton");
        Assert.Equal([Textos.DisenoCancion_Imagen_NoSeLee], _notices.Messages);
        Assert.Empty(Copies);

        b.Window.AskImage = () => System.IO.Path.Combine(_folder, "no-esta.png");
        b.Press("AddImageButton");
        Assert.Equal(2, _notices.Messages.Count);
        b.Window.AskImage = () => null;
        b.Press("AddImageButton");
        Assert.Equal(2, _notices.Messages.Count);
        Assert.Empty(b.Vm.OverrideOf(0)!.FreeElements);
        b.Window.Close();
    }

    [AvaloniaFact]
    public void A_very_large_picture_starts_at_half_the_screen()
    {
        var b = Open();
        b.Window.AskImage = () => Png(5000, 1000);
        b.Press("AddImageButton");
        Assert.Equal((960, 192), (b.Element.Width, b.Element.Height));
        b.Window.Close();
    }

    [AvaloniaFact]
    public void Every_control_of_the_section_writes_what_it_says()
    {
        var b = Open();
        b.Shape(1);
        b.Get<TextBox>("ShapeColorBox").Text = "#102030";
        b.Get<Slider>("OpacitySlider").Value = 45;
        b.Get<Slider>("CornerSlider").Value = 90;
        b.Get<CheckBox>("BehindCheck").IsChecked = false;
        b.Get<CheckBox>("ElementShadowCheck").IsChecked = true;
        b.Get<Slider>("ShadowStrengthSlider").Value = 80;
        b.Get<Slider>("ShadowDistanceSlider").Value = 20;
        b.Get<Slider>("ShadowBlurSlider").Value = 30;
        b.Get<CheckBox>("BorderCheck").IsChecked = true;
        b.Get<Slider>("BorderWidthSlider").Value = 7;
        _picker.Answer = "#ABCDEF";
        b.Press("BorderColorButton");
        Assert.Equal("#FFFFFF", _picker.AskedWith);

        Assert.Equal(new SlideElement(ElementKind.Rounded, 560, 340, 800, 400, "#102030", 0.45, 90, 8, null, false,
            new ElementShadow(0.8, 20, 30), new ElementBorder(7, "#ABCDEF")), b.Element);
        Assert.Equal(b.Element, b.Get<SlideView>("Preview").Slide!.Override!.FreeElements[0]);

        b.Get<CheckBox>("ElementShadowCheck").IsChecked = false;
        b.Get<CheckBox>("BorderCheck").IsChecked = false;
        Assert.Null(b.Element.Shadow);
        Assert.Null(b.Element.Border);
        Assert.False(b.Get<Slider>("ShadowBlurSlider").IsEffectivelyEnabled);

        b.Shape(3);
        b.Get<Slider>("ThicknessSlider").Value = 22;
        b.Press("TurnLineButton");
        Assert.Equal((22, 40, 800), (b.Element.Thickness, b.Element.Width, b.Element.Height));
        Assert.Equal(400, b.Get<Border>("BoxBorder").Height);
        b.Window.Close();
    }

    [AvaloniaTheory]
    [InlineData("#12")]
    [InlineData("rgb(1,2,3)")]
    [InlineData("")]
    public void A_colour_half_typed_is_never_kept_nor_given_to_another_element(string typed)
    {
        var b = Open();
        b.Shape(0);
        var before = b.Vm.OverrideOf(0)!.FreeElements[0];
        b.Shape(2);
        b.Choose(b.Get<ComboBox>("BoxPicker").Items.Count - 2);
        var box = b.Get<TextBox>("ShapeColorBox");
        box.Focus();
        box.Text = typed;
        ScreenBenchTests.Settle();
        Assert.Equal(before, b.Element);

        b.Choose(b.Get<ComboBox>("BoxPicker").Items.Count - 1);
        Assert.Equal("#3B82F6", box.Text);
        box.Focus();
        box.Text = typed;
        b.Get<Slider>("OpacitySlider").Focus();
        ScreenBenchTests.Settle();
        Assert.Equal("#3B82F6", box.Text);
        Assert.All(b.Vm.OverrideOf(0)!.FreeElements, e => Assert.Equal("#3B82F6", e.Color));
        b.Window.Close();
    }

    [AvaloniaFact]
    public void A_text_box_gets_its_card_and_a_look_at_it_changes_nothing()
    {
        var b = Open();
        b.Press("AddTextButton");
        var before = b.Vm.OverrideOf(0)!.TextBoxes[0];
        b.Get<RadioButton>("ElementSectionPill").IsChecked = true;
        ScreenBenchTests.Settle();
        Assert.Equal(before, b.Vm.OverrideOf(0)!.TextBoxes[0]);
        Assert.True(b.Get<Control>("CardPanel").IsVisible);
        Assert.False(b.Get<Control>("LayerPanel").IsVisible);
        Assert.False(b.Get<TextBox>("CardColorBox").IsEffectivelyEnabled);

        b.Get<CheckBox>("CardCheck").IsChecked = true;
        Assert.Equal("#B3000000", b.Vm.OverrideOf(0)!.TextBoxes[0].Fill);
        b.Get<TextBox>("CardColorBox").Text = "#FF0000";
        b.Get<Slider>("CardOpacitySlider").Value = 100;
        Assert.Equal("#FFFF0000", b.Vm.OverrideOf(0)!.TextBoxes[0].Fill);
        b.Get<CheckBox>("CardCheck").IsChecked = false;
        Assert.Null(b.Vm.OverrideOf(0)!.TextBoxes[0].Fill);
        b.Window.Close();
    }

    [AvaloniaFact]
    public void The_mouse_chooses_moves_and_stretches()
    {
        var b = Open();
        b.Shape(2); // circle 760,340 400×400
        b.Choose(0);

        // A click on it: smaller than the words' box, it is the one chosen.
        TestMouse.Click(b.Window, b.On(960, 540));
        ScreenBenchTests.Settle();
        Assert.Equal("Círculo", b.Get<ComboBox>("BoxPicker").SelectedItem);

        // Away from the click, or it would be a double click.
        b.Window.MouseDown(b.On(1040, 460), MouseButton.Left);
        b.Window.MouseMove(b.On(1140, 560));
        b.Window.MouseUp(b.On(1140, 560), MouseButton.Left);
        ScreenBenchTests.Settle();
        Assert.InRange(b.Element.X, 857, 863);
        Assert.InRange(b.Element.Y, 437, 443);

        var (right, bottom) = (b.Element.X + b.Element.Width, b.Element.Y + b.Element.Height);
        b.Window.MouseDown(b.On(right, bottom), MouseButton.Left);
        b.Window.MouseMove(b.On(right + 60, bottom + 20));
        b.Window.MouseMove(b.On(right + 120, bottom + 60));
        b.Window.MouseUp(b.On(right + 120, bottom + 60), MouseButton.Left);
        ScreenBenchTests.Settle();
        Assert.True(b.Element.Width > 480, b.Element.ToString());
        Assert.Equal(b.Element.Width, b.Element.Height, 1);

        // A double click writes on the words, never on a shape.
        TestMouse.DoubleClick(b.Window, b.On(b.Element.X + 200, b.Element.Y + 200));
        ScreenBenchTests.Settle();
        Assert.False(b.Get<Control>("InlineEditor").IsVisible);
        b.Window.Close();
    }

    [AvaloniaFact]
    public void The_keys_move_it_and_the_exact_fields_place_it()
    {
        var b = Open();
        b.Shape(3); // line 560,700 800×40
        b.Get<Border>("BoxBorder").Focus();
        b.Window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        ScreenBenchTests.Settle();
        Assert.True(b.Element.X > 560);
        Assert.Equal((800, 40), (b.Element.Width, b.Element.Height));

        b.Get<RadioButton>("BoxSectionPill").IsChecked = true;
        b.Get<NumericField>("BoxXField").Value = 10;
        Assert.Equal((10, 700, 800, 40), (b.Element.X, b.Element.Y, b.Element.Width, b.Element.Height));
        b.Get<NumericField>("BoxHField").Value = 30;
        Assert.Equal((10, 700, 800, 30), (b.Element.X, b.Element.Y, b.Element.Width, b.Element.Height));

        // Tab goes on to the words; Shift+Tab, back to the line.
        b.Get<Border>("BoxBorder").Focus();
        b.Window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
        ScreenBenchTests.Settle();
        Assert.Equal(0, b.Get<ComboBox>("BoxPicker").SelectedIndex);
        Assert.Equal(100, b.Get<NumericField>("BoxWField").Minimum);
        b.Window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.Shift);
        ScreenBenchTests.Settle();
        Assert.Equal("Línea", b.Get<ComboBox>("BoxPicker").SelectedItem);
        b.Window.Close();
    }

    [AvaloniaFact]
    public void Order_and_removal_work_on_the_chosen_one_and_cancel_keeps_the_song()
    {
        var b = Open();
        b.Shape(0);
        b.Shape(2);
        Assert.False(b.Get<Button>("BringForwardButton").IsEnabled);
        b.Press("SendBackButton");
        Assert.Equal([ElementKind.Circle, ElementKind.Rectangle], b.Vm.OverrideOf(0)!.FreeElements.Select(e => e.Kind));
        b.Press("BringForwardButton");
        b.Press("RemoveBoxButton");
        Assert.Equal(ElementKind.Rectangle, Assert.Single(b.Vm.OverrideOf(0)!.FreeElements).Kind);
        Assert.Equal(0, b.Get<ComboBox>("BoxPicker").SelectedIndex);
        b.Press("CancelButton");
        Assert.Empty(b.Song.Sections[0].GetOverride()?.FreeElements ?? []);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Repeating_puts_it_everywhere_and_taking_it_off_one_slide_leaves_the_others(bool sermon)
    {
        var b = Open(sermon);
        b.Shape(3);
        var line = b.Element;
        b.Press("RepeatButton");
        b.Press("RepeatButton");
        Assert.Equal([$"Se puso en {b.Vm.SlideCount - 1} diapositivas más.", "Las demás diapositivas ya lo tenían."], _notices.Messages);

        b.Press("RemoveBoxButton");
        b.Press("ApplyToAllButton");
        b.Get<ListBox>("SlidesList").SelectedIndex = 1;
        ScreenBenchTests.Settle();
        b.Press("ResetSlideButton");
        b.Press("SaveButton");
        Assert.Empty(b.Song.Sections[0].GetOverride()?.FreeElements ?? []);
        Assert.All(b.Song.Sections.Skip(1), s => Assert.Equal(line, Assert.Single(s.GetOverride()!.FreeElements)));
    }

    [AvaloniaFact]
    public void A_picture_two_slides_share_stays_on_the_disk_when_one_drops_it()
    {
        var b = Open();
        b.Window.AskImage = () => Png(300, 300);
        b.Press("AddImageButton");
        var name = b.Element.Image;
        b.Press("RepeatButton");
        b.Press("RemoveBoxButton");
        b.Press("SaveButton");
        Assert.NotNull(SlideImages.PathOf(name));
        Assert.Equal(name, b.Song.Sections[1].GetOverride()!.FreeElements[^1].Image);
    }

    private string[] Saved => [.. OwnSlideLayoutSettings.Current!.All.Select(l => l.Name)];

    [AvaloniaFact]
    public void A_design_is_saved_and_a_taken_name_is_asked()
    {
        var b = Open();
        Assert.False(Assert.Single(b.Window.LayoutRows()).IsEnabled);
        b.Shape(2);
        b.Window.AskLayoutName = () => null;
        b.Press("SaveLayoutButton");
        Assert.Empty(Saved);

        b.Window.AskLayoutName = () => " Marco ";
        b.Press("SaveLayoutButton");
        Assert.Equal(["Marco"], Saved);
        Assert.Equal("Quedó guardado como «Marco». Lo encontrás en «Mis diseños».", _notices.Messages.Single());

        b.Press("SaveLayoutButton"); // the question is closed: nothing changes
        Assert.Equal(["Marco"], Saved);
        b.Window.Close();
    }

    [AvaloniaTheory]
    [InlineData("Reemplazarlo", 1)]
    [InlineData("Guardar los dos", 2)]
    public void A_taken_name_replaces_or_keeps_both(string answer, int count)
    {
        var b = Open();
        b.Shape(2);
        OwnSlideLayoutSettings.Current!.Add(new SlideOverride(), "Marco");
        b.Window.AskLayoutName = () => "marco";
        var asked = new Pressing(answer);
        PlatformServices.Notices = asked;
        b.Press("SaveLayoutButton");
        Assert.Equal(count, Saved.Length);
        Assert.Single(OwnSlideLayoutSettings.Current!.All[^1].Look.FreeElements);
        b.Window.Close();
    }

    /// <summary>Presses that button where there is one, the only one otherwise.</summary>
    private sealed class Pressing(string button) : INotices
    {
        public int Ask(string message, string? title, NoticeKind kind, IReadOnlyList<string> buttons,
            int defaultIndex, int cancelIndex, bool destructive) => Math.Max(0, buttons.ToList().IndexOf(button));
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Putting_a_design_asks_only_when_the_slide_would_lose_something(bool sermon)
    {
        var b = Open(sermon);
        OwnSlideLayoutSettings.Current!.Add(new SlideOverride { BoxX = 100, BoxY = 100, BoxWidth = 900, BoxHeight = 500 }, "Vacío_1");
        var words = b.Vm.BuildSlide(0).MainText;
        void Put()
        {
            b.Window.LayoutRows()[0].Click!();
            ScreenBenchTests.Settle();
        }

        Put();
        Assert.Empty(_notices.Messages);
        Assert.Equal(100, b.Vm.OverrideOf(0)!.BoxX);
        Assert.Equal(words, b.Vm.BuildSlide(0).MainText);

        b.Shape(2);
        Put();
        Assert.Contains("«Vacío_1»", Assert.Single(_notices.Messages));
        Assert.Single(b.Vm.OverrideOf(0)!.FreeElements);

        _notices.Press = "Poner el diseño";
        Put();
        Assert.Empty(b.Vm.OverrideOf(0)!.FreeElements);
        Assert.Equal(0, b.Get<ComboBox>("BoxPicker").SelectedIndex);

        _notices.Press = null;
        b.Window.LayoutRows()[^1].Rows![0].Click!();
        Assert.Equal(["Vacío_1"], Saved);
        _notices.Press = "Borrar";
        b.Window.LayoutRows()[^1].Rows![0].Click!();
        Assert.Empty(Saved);
        b.Window.Close();
    }

    /// <summary>What goes to the screen is what the canvas shows, with many elements on one slide.</summary>
    [AvaloniaFact]
    public void The_projected_slide_is_the_canvas()
    {
        var b = Open();
        for (var i = 0; i < 24; i++)
            b.Shape(i % 4);
        b.Window.AskImage = () => Png(400, 200);
        b.Press("AddImageButton");
        b.Press("SaveButton");

        var saved = new SongDesignerViewModel(b.Song, DesignerSamples.SongTheme(), _picker, SampleFonts.Two());
        Assert.Equal(25, saved.BuildSlide(0).Override!.FreeElements.Count);
        Assert.Equal(Picture(b.Vm.BuildSlide(0)), Picture(saved.BuildSlide(0)));

        static byte[] Picture(SlideContent slide)
        {
            var window = new Window
            {
                Width = 960, Height = 540, Content = new SlideView { AnimateTransitions = false, Slide = slide },
            };
            window.Show();
            ScreenBenchTests.Settle();
            using var stream = new MemoryStream();
            using (var frame = window.CaptureRenderedFrame()!)
                frame.Save(stream, PngBitmapEncoderOptions.Default);
            window.Close();
            return stream.ToArray();
        }
    }

    /// <summary>At the smallest size of the window and in every language, no button nor name of the panel is cut.</summary>
    [AvaloniaTheory]
    [InlineData("es")]
    [InlineData("en")]
    [InlineData("it")]
    [InlineData("pt-BR")]
    [InlineData("qps-ploc")]
    public void Nothing_is_cut_in_a_small_window(string language)
    {
        using var _ = new LanguageSettingsTests.InLanguage(language);
        var b = Open(sermon: true);
        b.Window.Width = 1120;
        b.Window.Height = 600;
        ScreenBenchTests.Settle();
        foreach (var shape in new[] { 1, 3 })
        {
            b.Shape(shape);
            foreach (var pill in new[] { "ElementSectionPill", "BoxSectionPill" })
            {
                b.Get<RadioButton>(pill).IsChecked = true;
                ScreenBenchTests.Settle();
                NothingCut(b, $"{language} {shape} {pill}");
            }
        }

        b.Press("AddTextButton");
        b.Get<RadioButton>("ElementSectionPill").IsChecked = true;
        ScreenBenchTests.Settle();
        NothingCut(b, language + " card");
        ScreenBenchTests.Save(b.Window.CaptureRenderedFrame()!, "disenador-elemento-chico-" + language);
        b.Window.Close();
    }

    private static void NothingCut(Bench b, string where)
    {
        var panel = b.Get<TextBlock>("FormatTitle").FindAncestorOfType<Border>()!;
        var edge = panel.TranslatePoint(new Point(panel.Bounds.Width, 0), b.Window)!.Value.X;
        foreach (var control in panel.GetVisualDescendants().OfType<Control>()
                     .Where(c => c is Button or TextBlock && c.IsEffectivelyVisible))
        {
            var right = control.TranslatePoint(new Point(control.Bounds.Width, 0), b.Window)!.Value.X;
            Assert.True(right <= edge + 0.5, $"{where}: {control.Name} {(control as TextBlock)?.Text} {right} > {edge}");
            if (control is TextBlock { TextWrapping: TextWrapping.NoWrap } text)
                Assert.True(text.TextLayout.Width <= text.Bounds.Width + 1, $"{where}: «{text.Text}»");
        }

        // The bar is drawn over the content: nothing may be under it.
        foreach (var bar in panel.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.ScrollBar>()
                     .Where(x => x.IsEffectivelyVisible && x.Orientation == Avalonia.Layout.Orientation.Vertical && x.Bounds.Height > 80))
        {
            var left = bar.TranslatePoint(default, b.Window)!.Value.X;
            foreach (var control in ((Control)bar.TemplatedParent!).GetVisualDescendants().OfType<Control>()
                         .Where(c => c is Button or TextBlock or TextBox && c.IsEffectivelyVisible && c.FindAncestorOfType<Avalonia.Controls.Primitives.ScrollBar>() is null))
            {
                var right = control.TranslatePoint(new Point(control.Bounds.Width, 0), b.Window)!.Value.X;
                Assert.True(right <= left + 0.5, $"{where}: {control.Name} {(control as TextBlock)?.Text} {right} > {left}");
            }
        }

        foreach (var scroll in panel.GetVisualDescendants().OfType<ScrollViewer>().Where(s => s.IsEffectivelyVisible && s.Bounds.Width > 200))
        {
            var foot = scroll.TranslatePoint(new Point(0, scroll.Bounds.Height), b.Window)!.Value.Y;
            Assert.True(foot <= b.Window.Bounds.Height && scroll.Bounds.Height > 80, $"{where}: {scroll.Bounds}");
        }
    }

    // ── Revisión de la 28ab ──────────────────────────────────────

    private string[] Copies => Directory.Exists(SlideImages.Folder) ? Directory.GetFiles(SlideImages.Folder) : [];

    [AvaloniaFact]
    public void Cancelling_leaves_no_picture_behind_unless_a_design_or_another_song_uses_it()
    {
        var b = Open();
        b.Window.AskImage = () => Png(300, 100);
        b.Press("AddImageButton");
        Assert.Single(Copies);
        b.Press("CancelButton");
        Assert.Empty(Copies);

        // Brought and taken off again, then saved.
        b = Open();
        b.Window.AskImage = () => Png(300, 100);
        b.Press("AddImageButton");
        b.Press("RemoveBoxButton");
        b.Press("SaveButton");
        Assert.Empty(Copies);

        // One a saved design has.
        b = Open();
        b.Window.AskImage = () => Png(300, 100);
        b.Window.AskLayoutName = () => "Logo";
        b.Press("AddImageButton");
        Assert.NotNull(ThumbnailDecor.Picture(b.Element.Image));
        b.Press("SaveLayoutButton");
        b.Window.Close();
        Assert.Single(Copies);

        // One that was there before (another song's).
        OwnSlideLayoutSettings.Current!.Delete("Logo");
        b = Open();
        b.Window.AskImage = () => Png(300, 100);
        b.Press("AddImageButton");
        b.Press("CancelButton");
        Assert.Single(Copies);
    }

    [AvaloniaFact]
    public void Two_pictures_with_one_name_are_two_files()
    {
        var b = Open();
        b.Window.AskImage = () => Png(300, 100);
        b.Press("AddImageButton");
        var first = b.Element.Image;
        b.Window.AskImage = () => Png(300, 100, Brushes.Red);
        b.Press("AddImageButton");
        Assert.NotEqual(first, b.Element.Image);
        b.Press("SaveButton");
        Assert.Equal(2, Copies.Length);
    }

    [AvaloniaFact]
    public void A_huge_picture_is_refused_and_a_cut_one_is_asked_about()
    {
        // A real header of 20000×20000 and nothing else: it is refused for its size alone.
        var huge = System.IO.Path.Combine(_folder, "enorme.png");
        using (var tiny = new SkiaSharp.SKBitmap(1, 1))
        {
            var png = tiny.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100).ToArray();
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(png.AsSpan(16), 20000);
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(png.AsSpan(20), 20000);
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(29), Crc(png.AsSpan(12, 17)));
            File.WriteAllBytes(huge, png);
            using var codec = SkiaSharp.SKCodec.Create(huge);
            Assert.Equal(20000, codec.Info.Width);
        }

        static uint Crc(ReadOnlySpan<byte> bytes)
        {
            var crc = 0xFFFFFFFFu;
            foreach (var x in bytes)
            {
                crc ^= x;
                for (var i = 0; i < 8; i++)
                    crc = (crc & 1) != 0 ? crc >> 1 ^ 0xEDB88320u : crc >> 1;
            }

            return ~crc;
        }

        // With an accent in its path too.
        var cut = System.IO.Path.Combine(_folder, "cortáda.png");
        using (var noise = new SkiaSharp.SKBitmap(300, 300))
        {
            var random = new Random(1);
            for (var i = 0; i < 90000; i++)
                noise.SetPixel(i % 300, i / 300, new SkiaSharp.SKColor((uint)random.Next() | 0xFF000000));
            using var data = noise.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
            File.WriteAllBytes(cut, data.ToArray());
            Assert.True(ThumbnailDecor.CanRead(cut, out var partial));
            Assert.False(partial);
            File.WriteAllBytes(cut, data.ToArray()[..(int)(data.Size / 2)]);
        }

        var b = Open();
        foreach (var file in new[] { huge, cut })
        {
            b.Window.AskImage = () => file;
            b.Press("AddImageButton");
        }

        Assert.Equal([Textos.DisenoCancion_Imagen_NoSeLee, Textos.DisenoCancion_Imagen_Incompleta], _notices.Messages);
        Assert.Empty(Copies);
        Assert.Empty(b.Vm.OverrideOf(0)!.FreeElements);

        // «Agregarla igual»: some whole pictures only look cut.
        _notices.Press = Textos.DisenoCancion_Imagen_AgregarIgual;
        b.Press("AddImageButton");
        Assert.Single(Copies);
        Assert.Single(b.Vm.OverrideOf(0)!.FreeElements);
        _notices.Press = null;
        b.Window.Close();
    }

    /// <summary>A JPG whose end mark a phone left out is whole: it is asked about, not refused.</summary>
    [AvaloniaFact]
    public void A_picture_without_its_end_mark_can_be_added()
    {
        var path = System.IO.Path.Combine(_folder, "celular.jpg");
        using (var picture = new SkiaSharp.SKBitmap(300, 200))
        using (var data = picture.Encode(SkiaSharp.SKEncodedImageFormat.Jpeg, 90))
            File.WriteAllBytes(path, data.ToArray()[..^2]);
        var b = Open();
        b.Window.AskImage = () => path;

        b.Press("AddImageButton");
        Assert.Equal([Textos.DisenoCancion_Imagen_Incompleta], _notices.Messages);
        Assert.Empty(Copies);

        _notices.Press = Textos.DisenoCancion_Imagen_AgregarIgual;
        b.Press("AddImageButton");
        Assert.Single(b.Vm.OverrideOf(0)!.FreeElements);
        _notices.Press = null;
        b.Window.Close();
    }

    /// <summary>The folder had lost the picture of another song: adding it here brought it back, and cancelling must not take it again.</summary>
    [AvaloniaTheory]
    [InlineData("used")]
    [InlineData("cannot be read")]
    [InlineData("not told")]
    public void Cancelling_never_takes_a_picture_the_library_may_use(string library)
    {
        var song = DesignerSamples.Song();
        var vm = new SongDesignerViewModel(song, DesignerSamples.SongTheme(), _picker, SampleFonts.Two());
        var window = library == "not told" ? new SongDesignerWindow(vm, 0) : new SongDesignerWindow(vm, 0)
        {
            PictureInUse = _ => library == "used" ? true : throw new IOException("the library cannot be read"),
        };
        window.Show();
        ScreenBenchTests.Settle();
        var b = new Bench(window, vm, song);
        b.Window.AskImage = () => Png(300, 100);
        b.Press("AddImageButton");

        b.Press("CancelButton");

        Assert.Single(Copies);
    }

    [AvaloniaFact]
    public void Half_dragged_when_the_slide_or_the_box_changes_it_stays_where_it_was_and_moves_nothing_else()
    {
        var b = Open();
        b.Shape(2); // circle 760,340 400×400
        var words = b.Vm.OverrideOf(0)!.BoxX;
        void Drag()
        {
            b.Window.MouseDown(b.On(b.Element.X + 200, b.Element.Y + 200), MouseButton.Left);
            b.Window.MouseMove(b.On(b.Element.X + 300, b.Element.Y + 200));
        }

        Drag();
        b.Get<ListBox>("SlidesList").SelectedIndex = 1;
        ScreenBenchTests.Settle();
        var second = b.Vm.OverrideOf(1)!;
        b.Window.MouseMove(b.On(300, 300));
        b.Window.MouseUp(b.On(300, 300), MouseButton.Left);
        ScreenBenchTests.Settle();
        Assert.Equal(second, b.Vm.OverrideOf(1));
        Assert.InRange(b.Vm.OverrideOf(0)!.FreeElements[0].X, 855, 865);

        b.Get<ListBox>("SlidesList").SelectedIndex = 0;
        ScreenBenchTests.Settle();
        b.Choose(b.Get<ComboBox>("BoxPicker").Items.Count - 1);
        Drag();
        b.Window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
        ScreenBenchTests.Settle();
        b.Window.MouseMove(b.On(300, 300));
        b.Window.MouseUp(b.On(300, 300), MouseButton.Left);
        ScreenBenchTests.Settle();
        Assert.Equal(words, b.Vm.OverrideOf(0)!.BoxX);
        Assert.InRange(b.Vm.OverrideOf(0)!.FreeElements[0].X, 955, 965);
        b.Window.Close();
    }

    [AvaloniaFact]
    public void A_handle_still_held_never_stretches_the_box_of_another_slide()
    {
        var b = Open();
        b.Shape(0); // rectangle 560,340 800×400
        b.Window.MouseDown(b.On(1360, 740), MouseButton.Left);
        b.Window.MouseMove(b.On(1400, 760));
        Assert.True(b.Element.Width > 800);
        b.Get<ListBox>("SlidesList").SelectedIndex = 1;
        ScreenBenchTests.Settle();
        var second = b.Vm.OverrideOf(1)!;
        b.Window.MouseMove(b.On(1000, 500));
        b.Window.MouseUp(b.On(1000, 500), MouseButton.Left);
        Assert.Equal(second, b.Vm.OverrideOf(1));
        b.Window.Close();
    }

    [AvaloniaFact]
    public void A_number_half_typed_belongs_to_the_one_it_was_typed_for()
    {
        var b = Open();
        b.Shape(0);
        b.Shape(2);
        b.Get<RadioButton>("BoxSectionPill").IsChecked = true;
        ScreenBenchTests.Settle();
        var before = b.Vm.OverrideOf(0)!.FreeElements;
        var entry = b.Get<NumericField>("BoxXField").GetVisualDescendants().OfType<TextBox>().First();
        entry.Focus();
        entry.Text = "-";
        ScreenBenchTests.Settle();
        b.Choose(b.Get<ComboBox>("BoxPicker").Items.Count - 2);
        b.Get<Border>("BoxBorder").Focus();
        ScreenBenchTests.Settle();
        Assert.Equal(before, b.Vm.OverrideOf(0)!.FreeElements);
        Assert.Equal("560", entry.Text);

        entry.Focus();
        entry.Text = "12";
        b.Window.Close(); // ✕: the song is as it was
        Assert.Empty(b.Song.Sections[0].GetOverride()?.FreeElements ?? []);
    }

    /// <summary>Pictures put from this designer, on a slide and in a design, go in the copy of the library and come back.</summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_pictures_travel_in_the_copy_of_the_library_and_come_back(bool sermon)
    {
        var here = System.IO.Path.Combine(_folder, "ecclesiacast.db");
        var there = System.IO.Path.Combine(Directory.CreateDirectory(System.IO.Path.Combine(_folder, "otra")).FullName, "ecclesiacast.db");
        SlideImages.Folder = SlideImages.FolderFor(here);
        try
        {
            using (var db = new EcclesiaCast.Data.Persistence.AppDbContext(here))
                Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.Migrate(db.Database);
            OwnSlideLayoutSettings.Load(new EcclesiaCast.Data.Persistence.SqliteSettingsStore(here));

            var b = Open(sermon);
            b.Window.AskLayoutName = () => "Logo";
            b.Window.AskImage = () => Png(300, 100, Brushes.Red);
            b.Press("AddImageButton");
            b.Press("SaveLayoutButton");
            b.Press("RemoveBoxButton");
            b.Window.AskImage = () => Png(200, 200);
            b.Press("AddImageButton");
            b.Shape(1);
            var kept = b.Vm.OverrideOf(0)!.FreeElements;
            b.Press("SaveButton");
            b.Song.Id = 0;
            var id = new EcclesiaCast.Data.Persistence.SongRepository(here).Save(b.Song).Id;
            var files = Copies.ToDictionary(f => System.IO.Path.GetFileName(f)!, File.ReadAllBytes);
            Assert.Equal(2, files.Count);

            var copy = System.IO.Path.Combine(_folder, "copia.ecbackup");
            EcclesiaCast.Data.Persistence.LibraryPackage.Create(here, copy, []);
            Directory.Delete(SlideImages.Folder, recursive: true);
            EcclesiaCast.Data.Persistence.LibraryPackage.StageRestore(
                copy, there, EcclesiaCast.Data.Persistence.LibraryPackage.RestoredFilesFolder(there));
            EcclesiaCast.Data.Persistence.DatabaseBackup.ApplyPendingRestore(there);

            SlideImages.Folder = SlideImages.FolderFor(there);
            Assert.Equal(files.OrderBy(f => f.Key), Copies.ToDictionary(f => System.IO.Path.GetFileName(f)!, File.ReadAllBytes).OrderBy(f => f.Key));
            var back = new EcclesiaCast.Data.Persistence.SongRepository(there).Get(id)!;
            Assert.Equal(kept, back.Sections[0].GetOverride()!.FreeElements);
            Assert.NotNull(ThumbnailDecor.Picture(kept[0].Image));
            var layout = Assert.Single(new OwnSlideLayouts(new EcclesiaCast.Data.Persistence.SqliteSettingsStore(there)).All);
            Assert.NotNull(ThumbnailDecor.Picture(layout.Look.FreeElements[0].Image));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        }
    }

    /// <summary>A saved design on each shape of screen: the picture keeps its proportion and nothing leaves the screen.</summary>
    [AvaloniaTheory]
    [InlineData(16, 9)]
    [InlineData(3, 2)]
    [InlineData(9, 16)]
    public void A_saved_design_is_projected_whole_on_every_shape(int across, int down)
    {
        var b = Open();
        b.Window.AskImage = () => Png(400, 200);
        b.Press("AddImageButton");
        b.Get<CheckBox>("BehindCheck").IsChecked = false;
        b.Window.AskLayoutName = () => "Logo";
        b.Press("SaveLayoutButton");
        b.Get<ListBox>("SlidesList").SelectedIndex = 1;
        ScreenBenchTests.Settle();
        b.Window.LayoutRows()[0].Click!();
        ScreenBenchTests.Settle();
        b.Press("SaveButton");

        var canvas = SlideCanvas.ForRatio((double)across / down);
        var view = new SlideView
        {
            AnimateTransitions = false, CanvasSource = new OutputCanvas(canvas), Slide = b.Vm.BuildSlide(1), State = OutputState.Content,
        };
        var window = new Window { Width = canvas.Width / 2, Height = canvas.Height / 2, Content = view };
        window.Show();
        ScreenBenchTests.Settle();
        using var frame = window.CaptureRenderedFrame()!;
        var lime = new List<(int X, int Y)>();
        for (var y = 0; y < frame.PixelSize.Height; y += 2)
            for (var x = 0; x < frame.PixelSize.Width; x += 2)
                if (IsLime(PixelAt(frame, new Point(x, y))))
                    lime.Add((x, y));

        // The green half of a 2:1 picture is a square.
        var (w, h) = (lime.Max(p => p.X) - lime.Min(p => p.X) + 2.0, lime.Max(p => p.Y) - lime.Min(p => p.Y) + 2.0);
        Assert.True(w > 40, $"{w}");
        Assert.InRange(w / h, 0.94, 1.06);
        Assert.InRange(lime.Max(p => p.X), frame.PixelSize.Width / 2 - 4, frame.PixelSize.Width / 2 + 2);
        window.Close();
    }

    /// <summary>The canvas of the window against the screen, point by point: transparency, shadow, stroke, opacity and a card.</summary>
    [AvaloniaFact]
    public void The_screen_shows_what_the_canvas_shows()
    {
        var b = Open();
        b.Window.AskImage = () => Png(400, 200);
        b.Press("AddImageButton");
        b.Get<Slider>("OpacitySlider").Value = 60;
        b.Get<CheckBox>("ElementShadowCheck").IsChecked = true;
        b.Get<CheckBox>("BorderCheck").IsChecked = true;
        b.Shape(1);
        b.Get<NumericField>("BoxXField").Value = 60;
        b.Get<CheckBox>("ElementShadowCheck").IsChecked = true;
        b.Get<Slider>("ShadowDistanceSlider").Value = 50;
        b.Get<Slider>("OpacitySlider").Value = 70;
        b.Press("AddTextButton");
        b.Get<CheckBox>("CardCheck").IsChecked = true;
        b.Get<TextBox>("CardColorBox").Text = "#802000";
        ScreenBenchTests.Settle();

        var window = new Window
        {
            Width = 960, Height = 540,
            Content = new SlideView { AnimateTransitions = false, Slide = b.Vm.BuildSlide(0), State = OutputState.Content },
        };
        window.Show();
        b.Get<Canvas>("Overlay").Opacity = 0;
        ScreenBenchTests.Settle();
        using var canvas = b.Window.CaptureRenderedFrame()!;
        using var screen = window.CaptureRenderedFrame()!;
        int points = 0, different = 0;
        var colours = new HashSet<Color>();
        for (var y = 9; y < 1080; y += 20)
            for (var x = 11; x < 1920; x += 20)
            {
                var (one, other) = (PixelAt(canvas, b.On(x, y)), PixelAt(screen, new Point(x / 2, y / 2)));
                colours.Add(other);
                points++;
                if (Math.Abs(one.R - other.R) + Math.Abs(one.G - other.G) + Math.Abs(one.B - other.B) > 36)
                    different++;
            }

        Assert.True(colours.Count > 20, $"{colours.Count}");
        Assert.True(different < points * 0.03, $"{different} / {points}"); // the edges, at another zoom
        window.Close();
        b.Window.Close();
    }

    /// <summary>A slide with only a picture is not in the lyrics: editing them must not take it away.</summary>
    [AvaloniaFact]
    public void A_slide_with_only_a_picture_survives_an_edit_of_the_lyrics()
    {
        var song = DesignerSamples.Song();
        var slides = song.Sections.Count;
        song.Sections.Insert(1, new SongSection { Label = "Nueva", Order = 1 });
        song.Sections[1].SetOverride(new SlideOverride(Elements: [SlideElement.Fresh(ElementKind.Circle)]));
        for (var i = 0; i < song.Sections.Count; i++)
            song.Sections[i].Order = i;

        var window = new SongEditorWindow(song, LibrarySamples.Themes());
        window.Show();
        ScreenBenchTests.Settle();
        window.GetVisualDescendants().OfType<Button>().Single(x => x.IsDefault || Equals(x.Content, "Guardar"))
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        var saved = window.Result!.Sections;
        Assert.Equal(slides + 1, saved.Count);
        Assert.Equal(ElementKind.Circle, Assert.Single(saved[1].GetOverride()!.FreeElements).Kind);
        Assert.Equal(song.Sections[2].StyleJson, saved[2].StyleJson);
    }
}
