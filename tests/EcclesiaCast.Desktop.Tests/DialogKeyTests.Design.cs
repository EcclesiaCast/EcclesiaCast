using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The keys of the windows of design (batch 17a).</summary>
public sealed partial class DialogKeyTests
{
    private static ColorPickerWindow Picker() =>
        new(DesignSamples.SettingsWithRecentColors(), "#2F63C9", allowTransparent: true);

    private static void FocusOn(Control control)
    {
        Assert.True(control.Focus(), control.Name ?? control.GetType().Name);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("HexBox")]
    [InlineData("HueSlider")]
    [InlineData("FineToggle")]
    public void The_colour_picker_enter_accepts(string? focused)
    {
        var window = Picker();
        var closed = Open(window);
        if (focused is not null)
        {
            Named<ToggleButton>(window, "FineToggle").IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            FocusOn(Named<Control>(window, focused));
        }

        Hit(window, PhysicalKey.Enter);

        Assert.True(closed());
        Assert.True(window.Accepted);
        Assert.Equal("#2F63C9", window.Result);

        // As in WPF, Enter on the toggle goes to «Aceptar» and leaves it as it was.
        if (focused == "FineToggle")
            Assert.True(Named<ToggleButton>(window, "FineToggle").IsChecked);
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("HexBox")]
    [InlineData("FineToggle")]
    public void The_colour_picker_escape_cancels(string? focused)
    {
        var window = Picker();
        var closed = Open(window);
        if (focused is not null)
            FocusOn(Named<Control>(window, focused));

        Hit(window, PhysicalKey.Escape);

        Assert.True(closed());
        Assert.False(window.Accepted);
    }

    [AvaloniaFact]
    public void Enter_on_a_swatch_takes_it_and_stays_open_as_a_button_does()
    {
        var window = Picker();
        var closed = Open(window);
        var swatch = Named<UniformGrid>(window, "PaletteGrid").Children.OfType<Button>().First();
        FocusOn(swatch);

        Hit(window, PhysicalKey.Enter);

        Assert.False(closed());
        Assert.Equal("#FFBFBF", Named<TextBox>(window, "HexBox").Text);
        window.Close();
    }

    [AvaloniaFact]
    public void Writing_a_code_and_moving_a_slider_change_the_colour()
    {
        var window = Picker();
        Open(window);
        var hex = Named<TextBox>(window, "HexBox");

        // Half a code is left as it was written.
        hex.Text = "#12";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("#12", hex.Text);

        hex.Text = "#ff0000";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("#FF0000", hex.Text);
        Assert.Equal(100, Named<Slider>(window, "SatSlider").Value);

        Named<Slider>(window, "HueSlider").Value = 120;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("#00FF00", hex.Text);

        Named<ToggleButton>(window, "FineToggle").IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        FocusOn(Named<Slider>(window, "ValSlider"));
        Press(window, PhysicalKey.ArrowLeft, RawInputModifiers.None);
        Assert.Equal(99.9, Named<Slider>(window, "ValSlider").Value, 3);
        window.Close();
    }

    [AvaloniaFact]
    public void Transparent_is_offered_only_when_asked_for()
    {
        var plain = new ColorPickerWindow(null, "#000000");
        Assert.False(Named<Button>(plain, "TransparentButton").IsVisible);
        Assert.False(Named<StackPanel>(plain, "RecentPanel").IsVisible);

        var window = Picker();
        var closed = Open(window);
        Named<Button>(window, "TransparentButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.True(closed());
        Assert.True(window.Accepted);
        Assert.Equal("TRANSPARENT", window.Result);
    }

    // ── El editor de temas ───────────────────────────────────────

    /// <summary>
    /// The control that takes the keys when the operator is on the one named:
    /// in a list, its chosen row; in a list one can write in, its text.
    /// </summary>
    private static Control Target(Window window, string name)
    {
        var control = Named<Control>(window, name);
        Dispatcher.UIThread.RunJobs();
        return control switch
        {
            ListBox list => list.ContainerFromIndex(Math.Max(0, list.SelectedIndex))!,
            ComboBox { IsEditable: true } combo => combo.GetVisualDescendants().OfType<TextBox>().Single(),
            _ => control,
        };
    }

    private static (ThemeManagerWindow Window, ThemeManagerViewModel Vm, Func<bool> Closed) Themes(bool forSong = false)
    {
        var (window, viewModel) = ThemeEditorSample.Make(forSong);
        viewModel.AskToSave = name => throw new InvalidOperationException($"Preguntó por {name}");
        return (window, viewModel, Open(window));
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Opening_the_theme_editor_and_walking_its_sections_changes_nothing(bool forSong)
    {
        var (window, vm, closed) = Themes(forSong);

        for (var section = 0; section <= 5; section++)
        {
            vm.SectionIndex = section;
            Dispatcher.UIThread.RunJobs();
        }

        Assert.False(vm.IsDirty);
        Assert.False(Named<TextBlock>(window, "DirtyMark").IsVisible);
        Assert.NotNull(vm.SelectedRow);
        Assert.Equal(vm.SelectedRow!.Theme.FontFamily, Named<ComboBox>(window, "FontCombo").Text);
        window.Close();
        Assert.True(closed());
        Assert.False(vm.ChangesMade);
    }

    [AvaloniaFact]
    public void A_font_that_is_not_installed_stays_as_the_theme_says()
    {
        var (window, vm, _) = Themes();

        vm.FontFamily = "Una letra que no está";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Una letra que no está", vm.FontFamily);
        Assert.Equal("Una letra que no está", Named<ComboBox>(window, "FontCombo").Text);

        // Chosen from the list, and written by hand.
        Named<ComboBox>(window, "FontCombo").SelectedItem = "Arial";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Arial", vm.FontFamily);
        ((TextBox)Target(window, "FontCombo")).Text = "Impact";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Impact", vm.FontFamily);

        vm.AskToSave = _ => false;
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("NameBox")]
    [InlineData("ThemeList")]
    [InlineData("FontCombo")]
    [InlineData("CaseCombo")]
    [InlineData("FitToWidthBox")]
    [InlineData("SongKindRadio")]
    [InlineData("BoldToggle")]
    [InlineData("BoxBorder")]
    public void The_theme_editor_closes_with_escape(string? focused)
    {
        var (window, vm, closed) = Themes();
        if (focused is not null)
            FocusOn(Target(window, focused));

        Hit(window, PhysicalKey.Escape);

        Assert.True(closed());
        Assert.False(vm.ChangesMade);
    }

    /// <summary>There is no default button: Enter neither closes nor changes anything, as in WPF.</summary>
    [AvaloniaTheory]
    [InlineData("NameBox")]
    [InlineData("TextColorBox")]
    [InlineData("ThemeList")]
    [InlineData("CaseCombo")]
    [InlineData("FitToWidthBox")]
    [InlineData("BibleKindRadio")]
    [InlineData("BoxBorder")]
    [InlineData("BoldToggle")]
    [InlineData("ShowBoxToggle")]
    public void Enter_does_nothing_on_the_fields_of_the_theme_editor(string focused)
    {
        var (window, vm, closed) = Themes();
        var row = vm.SelectedRow;
        var showBox = Named<ToggleButton>(window, "ShowBoxToggle").IsChecked;
        FocusOn(Target(window, focused));

        Hit(window, PhysicalKey.Enter);

        Assert.False(closed());
        Assert.False(vm.IsDirty);
        Assert.Same(row, vm.SelectedRow);
        Assert.False(Named<ComboBox>(window, "CaseCombo").IsDropDownOpen);
        Assert.Equal(showBox, Named<ToggleButton>(window, "ShowBoxToggle").IsChecked);
        window.Close();
    }

    [AvaloniaFact]
    public void Closing_with_changes_asks_and_can_stay()
    {
        var (window, vm, closed) = Themes();
        bool? answer = null;
        var asked = 0;
        vm.AskToSave = _ => { asked++; return answer; };
        Named<TextBox>(window, "NameBox").Text = "Otro nombre";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Otro nombre", vm.ThemeName);
        Assert.True(Named<TextBlock>(window, "DirtyMark").IsVisible);

        Hit(window, PhysicalKey.Escape);

        Assert.False(closed());
        Assert.Equal(1, asked);

        answer = false; // «No guardar»
        Hit(window, PhysicalKey.Escape);

        Assert.True(closed());
        Assert.False(vm.ChangesMade);
    }

    /// <summary>Avalonia raises Closing again when the whole program ends (an update, the system shutting down).</summary>
    [AvaloniaFact]
    public void Ending_the_program_asks_only_once()
    {
        var (window, vm) = ThemeEditorSample.Make(forSong: false);
        var closed = false;
        window.Closed += (_, _) => closed = true;
        var asked = 0;
        vm.AskToSave = _ => { asked++; return false; };
        var owner = new Window();
        var hold = true;
        owner.Closing += (_, e) => e.Cancel = hold;
        owner.Show();
        _ = window.ShowDialog(owner);
        Dispatcher.UIThread.RunJobs();
        Named<TextBox>(window, "NameBox").Text = "Otro nombre";
        Dispatcher.UIThread.RunJobs();

        owner.Close();
        Assert.False(closed);
        Assert.Equal(1, asked);

        hold = false;
        owner.Close();

        Assert.True(closed);
        Assert.Equal(1, asked);
    }

    [AvaloniaTheory]
    [InlineData(PhysicalKey.ArrowRight, false, 8, 0)]
    [InlineData(PhysicalKey.ArrowDown, false, 0, 8)]
    [InlineData(PhysicalKey.ArrowLeft, true, -2, 0)]
    [InlineData(PhysicalKey.ArrowUp, true, 0, -2)]
    public void The_arrows_move_the_text_box(PhysicalKey key, bool fine, double dx, double dy)
    {
        var (window, vm, _) = Themes();
        var box = Named<Border>(window, "BoxBorder");
        var (x, y, width, height) = (vm.BoxX, vm.BoxY, vm.BoxWidth, vm.BoxHeight);
        FocusOn(box);

        // What the window itself asks: the headless screen says Ctrl even on a Mac.
        var command = CommandKey.IsMac ? RawInputModifiers.Meta : RawInputModifiers.Control;
        Press(window, key, fine ? command : RawInputModifiers.None);

        Assert.Equal((x + dx, y + dy, width, height), (vm.BoxX, vm.BoxY, vm.BoxWidth, vm.BoxHeight));
        Assert.Equal(vm.BoxX / 2, Canvas.GetLeft(box));
        Assert.Equal(vm.BoxY / 2, Canvas.GetTop(box));
        Assert.True(vm.IsDirty);
        vm.AskToSave = _ => false;
        window.Close();
    }

    [AvaloniaFact]
    public void On_a_Mac_the_fine_step_of_the_text_box_goes_with_cmd()
    {
        // The window asks CommandKey (batch 23), so the Mac is tried here too.
        using var mac = CommandKey.Simulate(KeyModifiers.Meta);
        var (window, vm, _) = Themes();
        var x = vm.BoxX;
        FocusOn(Named<Border>(window, "BoxBorder"));

        Press(window, PhysicalKey.ArrowLeft, RawInputModifiers.Meta);
        Assert.Equal(x - 2, vm.BoxX);

        // Ctrl is no fine step on a Mac: the ordinary one.
        Press(window, PhysicalKey.ArrowLeft, RawInputModifiers.Control);
        Assert.Equal(x - 10, vm.BoxX);
        vm.AskToSave = _ => false;
        window.Close();
    }

    [AvaloniaFact]
    public void The_box_buttons_the_options_and_a_ready_made_look_reach_the_theme()
    {
        var (window, vm, _) = Themes();
        vm.AskToSave = _ => false;
        var box = Named<Border>(window, "BoxBorder");
        vm.BoxWidth = 800;
        vm.BoxHeight = 400;
        vm.RevertChangesCommand.Execute(null);
        Assert.Equal(vm.BoxWidth / 2, box.Width);

        DialogWindowTests.Press(window, "Centrar ↔");
        Assert.Equal((1920 - vm.BoxWidth) / 2, vm.BoxX);

        Named<RadioButton>(window, "AlignRightRadio").IsChecked = true;
        Assert.Equal(2, vm.AlignHIndex);

        Named<RadioButton>(window, "DarkBackdropRadio").IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, vm.BackdropIndex);
        Assert.True(Named<Control>(window, "DarkBackdrop").IsVisible);
        Assert.False(Named<Control>(window, "LightBackdrop").IsVisible);

        Named<ToggleButton>(window, "ShowBoxToggle").IsChecked = false;
        Assert.False(box.IsVisible);

        Assert.False(Named<RadioButton>(window, "BiblePill").IsVisible);
        Named<RadioButton>(window, "BibleKindRadio").IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(vm.IsBibleKind);
        Assert.True(Named<RadioButton>(window, "BiblePill").IsVisible);

        var card = Named<ItemsControl>(window, "PresetList")
            .GetVisualDescendants().OfType<Button>().ElementAt(1);
        Assert.NotNull(card.Command);
        card.Command!.Execute(card.CommandParameter);
        Dispatcher.UIThread.RunJobs();
        // The second ready-made look since 1.6.1 (the list grew with the gradients).
        Assert.Contains("Plantilla «Aurora»", vm.StatusText);
        window.Close();
    }
}
