using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using EcclesiaCast.Core.Stage;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The keys and the mouse of the stage designer (batch 17b).</summary>
public sealed partial class DialogKeyTests
{
    private static (StageDesignerWindow Window, StageDesignerViewModel Vm, Func<bool> Closed) Stage()
    {
        var (window, vm) = StageDesignerSample.Make(new FakeColorPicker { Answer = "#FF0000" });
        return (window, vm, Open(window));
    }

    /// <summary>The control that takes the keys: a number field's box, a list's chosen row, an editable list's text.</summary>
    private static Control StageTarget(Window window, string name) =>
        Named<Control>(window, name) is NumericField field
            ? field.FindControl<TextBox>("Entry")!
            : Target(window, name);

    /// <summary>A point of the 1920 × 1080 canvas in the window, whatever the size it is drawn at.</summary>
    private static Point OnStage(Window window, double x, double y) =>
        Named<Canvas>(window, "Overlay").TranslatePoint(new Point(x, y), window)!.Value;

    /// <summary>The overlay box of the sample: «Aviso al pie», chosen when the window opens.</summary>
    private static StageBox Chosen(StageDesignerViewModel vm) => vm.Selected!;

    [AvaloniaFact]
    public void The_stage_designer_opens_on_the_arrangement_in_use_with_its_last_box_chosen()
    {
        var (window, vm, _) = Stage();

        Assert.Equal("Cantantes", vm.Current.Name);
        Assert.Same(vm.Current.Boxes[^1], vm.Selected);
        Assert.Equal(vm.Current.Boxes.Count, Named<Canvas>(window, "Surface").Children.Count);
        Assert.True(Named<Grid>(window, "Selection").IsVisible);
        Assert.False(Named<Button>(window, "UseButton").IsEnabled);
        Assert.Equal(StageDesignerViewModel.KindHint(Chosen(vm).Kind), Named<TextBlock>(window, "KindHint").Text);
        Assert.False(Named<TextBox>(window, "FixedTextBox").IsVisible);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("LayoutPicker")]
    [InlineData("BoxList")]
    [InlineData("KindBox")]
    [InlineData("FontBox")]
    [InlineData("FontSizeField")]
    [InlineData("AlignCenter")]
    [InlineData("BoldBox")]
    [InlineData("XField")]
    [InlineData("Overlay")]
    public void The_stage_designer_closes_with_escape_without_saving(string? focused)
    {
        var (window, _, closed) = Stage();
        if (focused is not null)
            FocusOn(StageTarget(window, focused));

        Hit(window, PhysicalKey.Escape);

        Assert.True(closed());
        Assert.Null(window.Result);
    }

    /// <summary>«Guardar» is the default button: Enter saves from every field, as in WPF.</summary>
    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("LayoutPicker")]
    [InlineData("BoxList")]
    [InlineData("KindBox")]
    [InlineData("FontBox")]
    [InlineData("AlignCenter")]
    [InlineData("BoldBox")]
    [InlineData("Overlay")]
    public void Enter_saves_the_stage_without_changing_it(string? focused)
    {
        var (window, vm, closed) = Stage();
        var box = Chosen(vm);
        var before = (box.Kind, box.Align, box.Bold, box.X, box.Y, box.Width, box.Height);
        if (focused is not null)
            FocusOn(StageTarget(window, focused));

        Hit(window, PhysicalKey.Enter);

        Assert.True(closed());
        Assert.NotNull(window.Result);
        Assert.Equal("Cantantes", window.Result!.ActiveName);
        Assert.Equal(before, (box.Kind, box.Align, box.Bold, box.X, box.Y, box.Width, box.Height));
    }

    /// <summary>As in WPF, Enter in a number field rewrites it and goes no further.</summary>
    [AvaloniaTheory]
    [InlineData("FontSizeField")]
    [InlineData("XField")]
    public void Enter_in_a_number_field_does_not_save(string focused)
    {
        var (window, _, closed) = Stage();
        FocusOn(StageTarget(window, focused));

        Hit(window, PhysicalKey.Enter);

        Assert.False(closed());
        Assert.Null(window.Result);
        window.Close();
    }

    [AvaloniaFact]
    public void Enter_in_a_fixed_text_starts_a_new_line_and_does_not_save()
    {
        var (window, vm, closed) = Stage();
        Named<ListBox>(window, "BoxList").SelectedItem =
            ((IEnumerable<StageBoxChoice>)Named<ListBox>(window, "BoxList").ItemsSource!)
            .First(c => c.Box.Kind == StageBoxKind.FixedText);
        Dispatcher.UIThread.RunJobs();
        var text = Named<TextBox>(window, "FixedTextBox");
        Assert.True(text.IsVisible);
        FocusOn(text);
        text.CaretIndex = text.Text!.Length;

        Hit(window, PhysicalKey.Enter);
        Dispatcher.UIThread.RunJobs();

        Assert.False(closed());
        Assert.EndsWith("\n", Chosen(vm).Text.Replace("\r", string.Empty));
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(PhysicalKey.ArrowLeft, false, -1, 0)]
    [InlineData(PhysicalKey.ArrowUp, false, 0, -1)]
    [InlineData(PhysicalKey.ArrowLeft, true, -10, 0)]
    [InlineData(PhysicalKey.ArrowUp, true, 0, -10)]
    public void The_arrows_move_the_chosen_box_by_1_or_by_10_with_shift(PhysicalKey key, bool shift, double dx, double dy)
    {
        var (window, vm, closed) = Stage();
        var box = Chosen(vm);
        var (x, y) = (box.X, box.Y);
        FocusOn(Named<Canvas>(window, "Overlay"));

        Press(window, key, shift ? RawInputModifiers.Shift : RawInputModifiers.None);

        Assert.Equal((x + dx, y + dy), (box.X, box.Y));
        Assert.Equal(box.X, Named<NumericField>(window, "XField").Value);
        Assert.Equal(box.Y, Canvas.GetTop(Named<Grid>(window, "Selection")));
        Assert.False(closed());
        window.Close();
    }

    [AvaloniaFact]
    public void Delete_takes_the_chosen_box_away()
    {
        var (window, vm, _) = Stage();
        var box = Chosen(vm);
        var count = vm.Current.Boxes.Count;
        FocusOn(Named<Canvas>(window, "Overlay"));

        Hit(window, PhysicalKey.Delete);

        Assert.DoesNotContain(box, vm.Current.Boxes);
        Assert.Equal(count - 1, Named<Canvas>(window, "Surface").Children.Count);
        Assert.Equal(count - 1, ((IEnumerable<StageBoxChoice>)Named<ListBox>(window, "BoxList").ItemsSource!).Count());
        Assert.Same(vm.Current.Boxes[^1], vm.Selected);
        window.Close();
    }

    [AvaloniaFact]
    public void On_the_Mac_cmd_borrar_takes_the_chosen_box_away_and_borrar_alone_does_not()
    {
        using var mac = Services.CommandKey.Simulate(KeyModifiers.Meta);
        var (window, vm, _) = Stage();
        var box = Chosen(vm);
        FocusOn(Named<Canvas>(window, "Overlay"));

        Press(window, PhysicalKey.Backspace, RawInputModifiers.None);
        Assert.Contains(box, vm.Current.Boxes);

        Press(window, PhysicalKey.Backspace, RawInputModifiers.Meta);
        Assert.DoesNotContain(box, vm.Current.Boxes);
        window.Close();
    }

    [AvaloniaFact]
    public void On_Windows_borrar_does_not_take_the_chosen_box_away()
    {
        var (window, vm, _) = Stage();
        var box = Chosen(vm);
        FocusOn(Named<Canvas>(window, "Overlay"));

        Press(window, PhysicalKey.Backspace, RawInputModifiers.None);
        Press(window, PhysicalKey.Backspace, RawInputModifiers.Control);

        Assert.Contains(box, vm.Current.Boxes);
        window.Close();
    }

    /// <summary>
    /// Dragging with the mouse keeps in the view model where the box was plus what the
    /// pointer moved on the canvas, rounded and inside it: the same as WPF for the same drag.
    /// </summary>
    [AvaloniaFact]
    public void Dragging_a_box_moves_it_by_what_the_pointer_moved_on_the_canvas()
    {
        var (window, vm, _) = Stage();
        var grab = (X: 960.0, Y: 300.0);
        var first = vm.BoxAt(grab.X, grab.Y)!;
        var (x, y) = (first.X, first.Y);

        window.MouseDown(OnStage(window, grab.X, grab.Y), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.Same(first, vm.Selected);

        window.MouseMove(OnStage(window, grab.X - 30, grab.Y + 50));
        window.MouseUp(OnStage(window, grab.X - 30, grab.Y + 50), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        // Where WPF leaves it for the same drag: where it was plus what the pointer moved,
        // inside the canvas. The canvas is drawn small, so one window pixel is more than
        // one canvas pixel: allow the rounding of the way back.
        Assert.InRange(first.X - Math.Clamp(x - 30, 0, 1920 - first.Width), -2, 2);
        Assert.InRange(first.Y - Math.Clamp(y + 50, 0, 1080 - first.Height), -2, 2);
        Assert.NotEqual((x, y), (first.X, first.Y));
        Assert.Equal(Math.Round(first.X), first.X);
        Assert.Equal(first.X, Named<NumericField>(window, "XField").Value);
        Assert.False(vm.IsDragging);
        window.Close();
    }

    [AvaloniaFact]
    public void A_click_on_an_empty_spot_chooses_nothing_and_turns_the_panel_off()
    {
        var (window, vm, _) = Stage();
        var empty = Enumerable.Range(0, 54).Select(i => (X: 10.0, Y: i * 20.0 + 5))
            .First(p => vm.BoxAt(p.X, p.Y) is null);

        window.MouseDown(OnStage(window, empty.X, empty.Y), MouseButton.Left);
        window.MouseUp(OnStage(window, empty.X, empty.Y), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.Null(vm.Selected);
        Assert.False(Named<StackPanel>(window, "Props").IsEnabled);
        Assert.False(Named<Grid>(window, "Selection").IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void A_handle_stretches_the_box()
    {
        var (window, vm, _) = Stage();
        var box = Chosen(vm);
        var width = box.Width;
        var handle = Named<Grid>(window, "Selection").Children.OfType<Thumb>().Single(t => Equals(t.Tag, "E"));

        handle.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = new Vector(-200, 0) });
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(width - 200, box.Width);
        Assert.Equal(box.Width, Named<NumericField>(window, "WField").Value);
        window.Close();
    }

    [AvaloniaFact]
    public void The_panel_changes_the_chosen_box()
    {
        var (window, vm, _) = Stage();
        var box = Chosen(vm);

        Named<RadioButton>(window, "AlignLeft").IsChecked = true;
        Named<RadioButton>(window, "AlignLeft").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Named<NumericField>(window, "FontSizeField").Value = 60;
        Named<Button>(window, "ColorButton").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Named<ComboBox>(window, "KindBox").SelectedIndex = StageDesignerViewModel.Kinds.ToList().IndexOf(StageBoxKind.FixedText);
        Dispatcher.UIThread.RunJobs();
        Named<TextBox>(window, "FixedTextBox").Text = "Último coro";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(StageAlign.Left, box.Align);
        Assert.Equal(60, box.FontSize);
        Assert.Equal("#FF0000", box.Color);
        Assert.Equal("#FF0000", Named<TextBlock>(window, "ColorText").Text);
        Assert.Equal(StageBoxKind.FixedText, box.Kind);
        Assert.Equal("Último coro", box.Text);
        Assert.Contains((IEnumerable<StageBoxChoice>)Named<ListBox>(window, "BoxList").ItemsSource!,
            c => c.Text == StageDesignerViewModel.BoxTitle(box));
        window.Close();
    }
}
