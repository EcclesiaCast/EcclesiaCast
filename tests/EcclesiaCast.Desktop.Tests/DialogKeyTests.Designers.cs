using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The keys and the mouse of the designers (batch 17b).</summary>
public sealed partial class DialogKeyTests
{
    // ── El diseñador de canciones ────────────────────────────────

    private static (SongDesignerWindow Window, SongDesignerViewModel Vm, EcclesiaCast.Core.Songs.Song Song, Func<bool> Closed) SongDesigner()
    {
        var song = ScreenSamples.DesignerSamples.Song();
        var vm = new SongDesignerViewModel(
            song, ScreenSamples.DesignerSamples.SongTheme(), new FakeColorPicker(), SampleFonts.Two());
        var window = new SongDesignerWindow(vm, selectIndex: 1);
        return (window, vm, song, Open(window));
    }

    /// <summary>A point of the canvas (960 × 540) in the window, whatever the zoom.</summary>
    private static Point OnCanvas(Window window, double x, double y) =>
        Named<Canvas>(window, "Overlay").TranslatePoint(new Point(x, y), window)!.Value;

    [AvaloniaFact]
    public void Walking_the_slides_and_the_boxes_and_saving_changes_nothing()
    {
        var (window, vm, song, closed) = SongDesigner();
        var before = song.Sections.Select(s => (s.Text, s.StyleJson)).ToList();

        foreach (var slide in new[] { 0, 2, 1 })
        {
            Named<ListBox>(window, "SlidesList").SelectedIndex = slide;
            Dispatcher.UIThread.RunJobs();
        }
        Named<ComboBox>(window, "BoxPicker").SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();
        Named<RadioButton>(window, "BoxSectionPill").IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        DialogWindowTests.Press(window, "Guardar");

        Assert.True(closed());
        Assert.True(vm.Saved);
        Assert.Equal(before, song.Sections.Select(s => (s.Text, s.StyleJson)));
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("SlidesList")]
    [InlineData("BoxPicker")]
    [InlineData("FontCombo")]
    [InlineData("ColorBox")]
    [InlineData("CaseCombo")]
    [InlineData("BoldToggle")]
    [InlineData("HLeft")]
    [InlineData("ShadowCheck")]
    [InlineData("BoxBorder")]
    public void The_song_designer_closes_with_escape_without_saving(string? focused)
    {
        var (window, vm, _, closed) = SongDesigner();
        if (focused is not null)
            FocusOn(Target(window, focused));

        Hit(window, PhysicalKey.Escape);

        Assert.True(closed());
        Assert.False(vm.Saved);
    }

    /// <summary>There is no default button: Enter neither closes nor changes anything, as in WPF.</summary>
    [AvaloniaTheory]
    [InlineData("SlidesList")]
    [InlineData("BoxPicker")]
    [InlineData("FontCombo")]
    [InlineData("ColorBox")]
    [InlineData("CaseCombo")]
    [InlineData("BoldToggle")]
    [InlineData("HLeft")]
    [InlineData("ShadowCheck")]
    [InlineData("FitWidthCheck")]
    [InlineData("TextSectionPill")]
    [InlineData("BoxBorder")]
    public void Enter_does_nothing_on_the_fields_of_the_song_designer(string focused)
    {
        var (window, vm, _, closed) = SongDesigner();
        var design = vm.OverrideOf(1);
        FocusOn(Target(window, focused));

        Hit(window, PhysicalKey.Enter);

        Assert.False(closed());
        Assert.Equal(design, vm.OverrideOf(1));
        Assert.Equal(1, Named<ListBox>(window, "SlidesList").SelectedIndex);
        Assert.False(Named<ComboBox>(window, "CaseCombo").IsDropDownOpen);
        Assert.False(Named<ComboBox>(window, "BoxPicker").IsDropDownOpen);
        Assert.True(Named<RadioButton>(window, "TextSectionPill").IsChecked);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(PhysicalKey.ArrowRight, false, 8, 0)]
    [InlineData(PhysicalKey.ArrowDown, false, 0, 8)]
    [InlineData(PhysicalKey.ArrowLeft, true, -2, 0)]
    [InlineData(PhysicalKey.ArrowUp, true, 0, -2)]
    public void The_arrows_move_the_chosen_box(PhysicalKey key, bool fine, double dx, double dy)
    {
        var (window, vm, _, _) = SongDesigner();
        var box = Named<Border>(window, "BoxBorder");
        var start = vm.OverrideOf(1)!;
        FocusOn(box);

        // What the window itself asks: the headless screen says Ctrl even on a Mac.
        var command = CommandKey.IsMac ? RawInputModifiers.Meta : RawInputModifiers.Control;
        Press(window, key, fine ? command : RawInputModifiers.None);

        var moved = vm.OverrideOf(1)!;
        Assert.Equal((start.BoxX + dx, start.BoxY + dy, start.BoxWidth), (moved.BoxX, moved.BoxY, moved.BoxWidth));
        Assert.Equal(moved.BoxX / 2, Canvas.GetLeft(box));
        Assert.Equal(moved.BoxX!.Value, Named<NumericField>(window, "BoxXField").Value);
        window.Close();
    }

    [AvaloniaFact]
    public void On_a_Mac_the_fine_step_of_the_chosen_box_goes_with_cmd()
    {
        using var mac = CommandKey.Simulate(KeyModifiers.Meta);
        var (window, vm, _, _) = SongDesigner();
        var start = vm.OverrideOf(1)!;
        FocusOn(Named<Border>(window, "BoxBorder"));

        Press(window, PhysicalKey.ArrowUp, RawInputModifiers.Meta);

        Assert.Equal(start.BoxY - 2, vm.OverrideOf(1)!.BoxY);
        window.Close();
    }

    [AvaloniaFact]
    public void Tab_walks_through_the_boxes_of_the_slide()
    {
        var (window, vm, _, _) = SongDesigner();
        FocusOn(Named<Border>(window, "BoxBorder"));

        Press(window, PhysicalKey.Tab, RawInputModifiers.None);
        Assert.Equal(0, vm.SelectedBox);
        Assert.Equal("Cuadro 1", Named<ComboBox>(window, "BoxPicker").SelectedItem);
        Assert.False(Named<ToggleButton>(window, "UnderlineToggle").IsEnabled);

        Press(window, PhysicalKey.Tab, RawInputModifiers.Shift);
        Assert.Equal(-1, vm.SelectedBox);
        Assert.True(Named<ToggleButton>(window, "UnderlineToggle").IsEnabled);
        window.Close();
    }

    /// <summary>The same drag as in WPF leaves the same place: both go through <see cref="ThemePreviewBox"/>.</summary>
    [AvaloniaFact]
    public void Dragging_the_box_with_the_mouse_moves_it_where_wpf_would()
    {
        var (window, vm, _, _) = SongDesigner();
        var start = vm.OverrideOf(1)!;
        var (x, y) = (start.BoxX!.Value / 2, start.BoxY!.Value / 2);

        window.MouseDown(OnCanvas(window, x + 10, y + 10), MouseButton.Left);
        window.MouseMove(OnCanvas(window, x + 30, y + 20));
        window.MouseMove(OnCanvas(window, x + 50, y + 30));
        window.MouseUp(OnCanvas(window, x + 50, y + 30), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        // What WPF writes for the same drag: the box moved on the canvas, in whole pixels of the slide.
        var expected = vm.PreviewBox(start).MovedTo(x + 40, y + 20);
        var moved = vm.OverrideOf(1)!;
        Assert.Equal(Math.Round(expected.X * 2), moved.BoxX!.Value, 1);
        Assert.Equal(start.BoxX!.Value + 80, moved.BoxX!.Value, 1);
        Assert.Equal(start.BoxY!.Value + 40, moved.BoxY!.Value, 1);
        Assert.Equal(start.BoxWidth, moved.BoxWidth);

        // Dragged past the edge it stays on the canvas.
        window.MouseDown(OnCanvas(window, x + 60, y + 40), MouseButton.Left);
        window.MouseMove(OnCanvas(window, 950, 535));
        window.MouseUp(OnCanvas(window, 950, 535), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        moved = vm.OverrideOf(1)!;
        Assert.Equal(1920 - moved.BoxWidth, moved.BoxX);
        Assert.Equal(1080 - moved.BoxHeight, moved.BoxY);
        window.Close();
    }

    [AvaloniaFact]
    public void A_click_on_another_box_chooses_it()
    {
        var (window, vm, _, _) = SongDesigner();

        // «Serie: Grandeza» sits at 60, 60 of the slide: 30, 30 of the canvas.
        window.MouseDown(OnCanvas(window, 40, 40), MouseButton.Left);
        window.MouseUp(OnCanvas(window, 40, 40), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, vm.SelectedBox);
        Assert.Equal(30, Canvas.GetLeft(Named<Border>(window, "BoxBorder")));
        window.Close();
    }

    [AvaloniaFact]
    public void A_new_slide_opens_for_writing_and_escape_keeps_the_words_without_closing()
    {
        var (window, vm, song, closed) = SongDesigner();

        Named<Button>(window, "NewSlideButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        var editor = Named<TextBox>(window, "InlineEditor");
        Assert.Equal(4, vm.SlideCount);
        Assert.Equal(2, Named<ListBox>(window, "SlidesList").SelectedIndex);
        Assert.True(editor.IsVisible);
        Assert.True(editor.IsFocused);

        window.KeyTextInput("Gloria a Dios");
        Dispatcher.UIThread.RunJobs();
        Hit(window, PhysicalKey.Escape);

        Assert.False(closed());
        Assert.False(editor.IsVisible);
        Assert.Equal("Gloria a Dios", vm.BuildSlide(2).MainText);

        DialogWindowTests.Press(window, "Guardar");
        Assert.True(closed());
        Assert.Equal(4, song.Sections.Count);
        Assert.Equal("Gloria a Dios", song.Sections[2].Text);
    }

    [AvaloniaFact]
    public void The_format_panel_reaches_the_chosen_box()
    {
        var picker = new FakeColorPicker { Answer = "#C43B3B" };
        var song = ScreenSamples.DesignerSamples.Song();
        var vm = new SongDesignerViewModel(song, ScreenSamples.DesignerSamples.SongTheme(), picker, SampleFonts.Two());
        var window = new SongDesignerWindow(vm, selectIndex: 1);
        Open(window);

        Named<ToggleButton>(window, "ItalicToggle").IsChecked = true;
        Named<ToggleButton>(window, "ItalicToggle").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Named<RadioButton>(window, "HLeft").IsChecked = true;
        Named<ComboBox>(window, "FontCombo").SelectedItem = "Arial";
        Named<NumericField>(window, "SizeField").Value = 70;
        Dispatcher.UIThread.RunJobs();
        Assert.False(Named<Button>(window, "RemoveBoxButton").IsEnabled);

        var over = vm.OverrideOf(1)!;
        Assert.True(over.Italic);
        Assert.Equal(EcclesiaCast.Core.Themes.HAlign.Left, over.AlignH);
        Assert.Equal("Arial", over.FontFamily);
        Assert.Equal(70, over.FontSize);

        DialogWindowTests.Press(window, "Aplicar formato a todas");
        Assert.Equal("Arial", vm.OverrideOf(0)!.FontFamily);

        // The colour picker over the window; the swatch follows.
        Named<ComboBox>(window, "BoxPicker").SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();
        Assert.True(Named<Button>(window, "RemoveBoxButton").IsEnabled);
        window.FindControl<Border>("ColorSwatch")!.FindLogicalAncestorOfType<Button>()!
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("#C43B3B", vm.OverrideOf(1)!.TextBoxes[0].Color);
        Assert.Equal("#F4B942", picker.AskedWith);
        window.Close();
    }
}
