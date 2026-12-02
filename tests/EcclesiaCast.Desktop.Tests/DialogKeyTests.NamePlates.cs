using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The keys of the name plate designer (batch 17b).</summary>
public sealed partial class DialogKeyTests
{
    private static (NamePlateDesignerWindow Window, NamePlateDesignerViewModel Vm, HandTimers Timers, Func<bool> Closed) Plates(
        FakeColorPicker? picker = null)
    {
        var timers = new HandTimers();
        var vm = new NamePlateDesignerViewModel(
            ScreenSamples.DesignerSamples.Plate(), NamePlateStyle.Presets, picker ?? new FakeColorPicker(),
            SampleFonts.Two(), timers, new AvaloniaUiDispatcher());
        var window = new NamePlateDesignerWindow(vm);
        return (window, vm, timers, Open(window));
    }

    private static void Click(Window window, string button)
    {
        Named<Button>(window, button).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>A number field takes the keys in its box.</summary>
    private static Control PlateTarget(Window window, string name) =>
        Named<Control>(window, name) is NumericField field
            ? field.FindControl<TextBox>("Entry")!
            : Target(window, name);

    [AvaloniaFact]
    public void The_name_plate_designer_opens_on_the_style_of_the_plate_and_shows_it()
    {
        var (window, vm, _, _) = Plates();

        Assert.Equal("Moderna", vm.Selected.Name);
        Assert.Equal(vm.Index, Named<ListBox>(window, "StyleList").SelectedIndex);
        Assert.Equal("Moderna", Named<TextBox>(window, "NameBox").Text);
        Assert.Equal("Moderna", Named<SlideView>(window, "Preview").NamePlate!.Style!.Name);
        window.Close();
    }

    [AvaloniaFact]
    public void Walking_the_styles_and_saving_changes_nothing()
    {
        var (window, vm, _, closed) = Plates();

        foreach (var index in new[] { 0, 2, 3, 4, 5, 1 })
        {
            Named<ListBox>(window, "StyleList").SelectedIndex = index;
            Dispatcher.UIThread.RunJobs();
        }

        DialogWindowTests.Press(window, "Guardar");

        Assert.True(closed());
        Assert.True(window.Saved);
        Assert.Equal(NamePlateStyle.Presets.Select(s => s.Clamped()), vm.Design.Styles.Select(s => s.Clamped()));
        Assert.Equal("Moderna", vm.Design.ChosenStyle);
    }

    [AvaloniaFact]
    public void A_field_touched_goes_to_the_style_and_to_the_preview()
    {
        var picker = new FakeColorPicker { Answer = "#C62E3B" };
        var (window, vm, _, _) = Plates(picker);

        Named<ComboBox>(window, "AlignBox").SelectedIndex = 2;
        Named<CheckBox>(window, "ShadowCheck").IsChecked = true;
        Named<NumericField>(window, "NameSizeField").Value = 80;
        Click(window, "AccentSwatch");

        Assert.Equal(NamePlateAlign.Right, vm.Selected.Align);
        Assert.True(vm.Selected.TextShadow);
        Assert.Equal(80, vm.Selected.NameSize);
        Assert.Equal("#E8B931", picker.AskedWith);
        Assert.Equal("#C62E3B", vm.Selected.AccentColor);
        Assert.Equal(vm.Selected, Named<SlideView>(window, "Preview").NamePlate!.Style);
        window.Close();
    }

    [AvaloniaFact]
    public void A_name_already_taken_is_not_kept_and_a_new_one_renames_the_list()
    {
        var (window, vm, _, _) = Plates();
        var name = Named<TextBox>(window, "NameBox");

        name.Text = "clásica";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Moderna", vm.Selected.Name);

        name.Text = "Moderna de domingo";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Moderna de domingo", vm.Selected.Name);
        Assert.Contains("Moderna de domingo", (IEnumerable<string>)Named<ListBox>(window, "StyleList").ItemsSource!);
        Assert.Equal(vm.Index, Named<ListBox>(window, "StyleList").SelectedIndex);
        window.Close();
    }

    [AvaloniaFact]
    public void Play_out_takes_the_plate_away_and_the_clock_brings_it_back()
    {
        var (window, vm, timers, _) = Plates();
        var preview = Named<SlideView>(window, "Preview");

        Click(window, "PlayOutButton");
        Assert.Null(preview.NamePlate);
        Assert.True(preview.AnimateTransitions);

        var back = Assert.Single(timers.Made);
        Assert.Equal(TimeSpan.FromMilliseconds(vm.Selected.ExitMs + 900), back.Interval);
        back.Fire();
        Assert.NotNull(preview.NamePlate);
        Assert.False(preview.AnimateTransitions);
        window.Close();
    }

    [AvaloniaFact]
    public void Play_in_brings_the_plate_in_with_its_movement_once_the_screen_is_idle()
    {
        var (window, _, _, _) = Plates();
        var preview = Named<SlideView>(window, "Preview");

        Click(window, "PlayInButton");
        Dispatcher.UIThread.RunJobs();

        Assert.NotNull(preview.NamePlate);
        Assert.True(preview.AnimateTransitions);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("StyleList")]
    [InlineData("NameBox")]
    [InlineData("TargetBox")]
    [InlineData("BackColorBox")]
    [InlineData("OpacitySlider")]
    [InlineData("CornerField")]
    [InlineData("NameOnAccentCheck")]
    [InlineData("FontBox")]
    public void The_name_plate_designer_closes_with_escape_without_saving(string? focused)
    {
        var (window, _, _, closed) = Plates();
        if (focused is not null)
            FocusOn(PlateTarget(window, focused));

        Hit(window, PhysicalKey.Escape);

        Assert.True(closed());
        Assert.False(window.Saved);
    }

    /// <summary>There is no default button: Enter neither closes nor changes anything, as in WPF.</summary>
    [AvaloniaTheory]
    [InlineData("StyleList")]
    [InlineData("NameBox")]
    [InlineData("TargetBox")]
    [InlineData("AccentBox")]
    [InlineData("BackColorBox")]
    [InlineData("OpacitySlider")]
    [InlineData("CornerField")]
    [InlineData("NameOnAccentCheck")]
    [InlineData("BoldCheck")]
    [InlineData("FontBox")]
    [InlineData("EnterBox")]
    public void Enter_does_nothing_on_the_fields_of_the_name_plate_designer(string focused)
    {
        var (window, vm, _, closed) = Plates();
        var before = vm.Selected;
        FocusOn(PlateTarget(window, focused));

        Hit(window, PhysicalKey.Enter);

        Assert.False(closed());
        Assert.Equal(before, vm.Selected);
        Assert.Equal(vm.Index, Named<ListBox>(window, "StyleList").SelectedIndex);
        foreach (var combo in new[] { "TargetBox", "AccentBox", "EnterBox", "FontBox" })
            Assert.False(Named<ComboBox>(window, combo).IsDropDownOpen, combo);
        window.Close();
    }
}
