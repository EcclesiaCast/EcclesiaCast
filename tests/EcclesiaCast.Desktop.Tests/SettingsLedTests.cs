using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Ajustes → Pantallas → «Pantalla LED» and Ajustes → «Canciones» (batch 28x),
/// worked with the mouse and the keys over the real program, and the word
/// «detenida» of the bar below. Nothing opens on the screen.
/// </summary>
[Collection("Programa")]
public sealed class SettingsLedTests
{
    private static SettingsWindow OpenSettings(ProgramTests.TestProgram program, string pill = "ScreensPill")
    {
        var dialog = program.Services.GetRequiredService<SettingsDialog>();
        dialog.Show();
        Dispatcher.UIThread.RunJobs();
        var window = dialog.Window!;
        Click(window, window.FindControl<RadioButton>(pill)!);
        return window;
    }

    private static T Named<T>(Window window, string name) where T : Control => window.FindControl<T>(name)!;

    private static void Click(Window window, Control control)
    {
        control.BringIntoView();
        Dispatcher.UIThread.RunJobs();
        var at = control.TranslatePoint(new Point(Math.Min(12, control.Bounds.Width / 2), control.Bounds.Height / 2), window)!.Value;
        TestMouse.Click(window, at);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Press(Window window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPressQwerty(key, modifiers);
        window.KeyReleaseQwerty(key, modifiers);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Type(Window window, string name, string text)
    {
        var box = Named<TextBox>(window, name);
        box.Focus();
        box.SelectAll();
        window.KeyTextInput(text);
        Dispatcher.UIThread.RunJobs();
    }

    private static MainViewModel Vm(ProgramTests.TestProgram program) =>
        program.Services.GetRequiredService<MainViewModel>();

    private static OutputWindow? Output(ProgramTests.TestProgram program) =>
        program.Services.GetRequiredService<ProjectionWindowService>().Window;

    private static Control Picture(OutputWindow output) => (Control)output.Projected.Parent!;

    [AvaloniaFact]
    public void The_box_switches_the_area_on_and_the_numbers_are_taken_with_enter_or_on_leaving()
    {
        using var program = new ProgramTests.TestProgram();
        var vm = Vm(program);
        var window = OpenSettings(program);
        var fields = Named<Grid>(window, "AreaFields");
        var width = Named<TextBox>(window, "AreaWidth");
        Assert.False(fields.IsEffectivelyEnabled);

        Click(window, Named<CheckBox>(window, "AreaOn"));
        Assert.True(vm.IsOutputAreaOn);
        Assert.True(fields.IsEffectivelyEnabled);
        Assert.Equal("1920", width.Text);

        // Half a number does nothing until Enter.
        Type(window, "AreaWidth", "1152");
        Assert.Equal(1920, vm.OutputAreaWidth);
        Press(window, PhysicalKey.Enter);
        Assert.Equal(1152, vm.OutputAreaWidth);
        Assert.Equal("1152", width.Text);
        Assert.True(window.IsVisible);
        Assert.True(width.IsFocused);

        // Or until the field is left.
        Type(window, "AreaHeight", "768");
        Assert.Equal(1080, vm.OutputAreaHeight);
        width.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(768, vm.OutputAreaHeight);
        Assert.Contains("1152×768", Named<TextBlock>(window, "AreaSummary").Text);

        // Too big comes back as what fits, and the box says so, also the second time.
        Type(window, "AreaWidth", "5000");
        Press(window, PhysicalKey.Enter);
        Assert.Equal("1920", width.Text);
        Type(window, "AreaWidth", "3000");
        Press(window, PhysicalKey.Enter);
        Assert.Equal("1920", width.Text);
        // The same on leaving the field.
        Type(window, "AreaWidth", "4000");
        Named<TextBox>(window, "AreaX").Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("1920", width.Text);
        window.Close();
    }

    [AvaloniaFact]
    public void Up_and_down_move_the_number_by_one_and_with_shift_by_ten()
    {
        using var program = new ProgramTests.TestProgram();
        var vm = Vm(program);
        var window = OpenSettings(program);
        Click(window, Named<CheckBox>(window, "AreaOn"));
        Type(window, "AreaWidth", "1000");
        Press(window, PhysicalKey.Enter);

        foreach (var (key, keys, expected) in new[]
        {
            (PhysicalKey.ArrowUp, RawInputModifiers.None, 1001),
            (PhysicalKey.ArrowUp, RawInputModifiers.Shift, 1011),
            (PhysicalKey.ArrowDown, RawInputModifiers.None, 1010),
            (PhysicalKey.ArrowDown, RawInputModifiers.Shift, 1000),
        })
        {
            Press(window, key, keys);
            Assert.Equal(expected, vm.OutputAreaWidth);
            Assert.Equal(expected.ToString(), Named<TextBox>(window, "AreaWidth").Text);
        }

        // Never below zero.
        Named<TextBox>(window, "AreaX").Focus();
        Press(window, PhysicalKey.ArrowDown, RawInputModifiers.Shift);
        Assert.Equal(0, vm.OutputAreaX);
        Press(window, PhysicalKey.ArrowUp, RawInputModifiers.Shift);
        Assert.Equal(10, vm.OutputAreaX);
        window.Close();
    }

    [AvaloniaFact]
    public void Where_it_goes_works_out_the_numbers_and_all_of_it_is_there_after_reopening()
    {
        using var program = new ProgramTests.TestProgram();
        var vm = Vm(program);
        var window = OpenSettings(program);
        Click(window, Named<CheckBox>(window, "AreaOn"));
        Type(window, "AreaWidth", "1152");
        Press(window, PhysicalKey.Enter);
        Type(window, "AreaHeight", "768");
        Press(window, PhysicalKey.Enter);

        var anchor = Named<ComboBox>(window, "AreaAnchor");
        anchor.SelectedIndex = 4; // En el medio
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("384", Named<TextBox>(window, "AreaX").Text);
        Assert.Equal("156", Named<TextBox>(window, "AreaY").Text);

        // By hand it is none of the places of the list.
        Type(window, "AreaX", "7");
        Press(window, PhysicalKey.Enter);
        Assert.Equal(9, anchor.SelectedIndex);
        window.Close();

        var again = OpenSettings(program);
        Assert.True(Named<CheckBox>(again, "AreaOn").IsChecked);
        Assert.Equal("1152", Named<TextBox>(again, "AreaWidth").Text);
        Assert.Equal("768", Named<TextBox>(again, "AreaHeight").Text);
        Assert.Equal("7", Named<TextBox>(again, "AreaX").Text);
        Assert.Equal("156", Named<TextBox>(again, "AreaY").Text);
        Assert.Equal(9, Named<ComboBox>(again, "AreaAnchor").SelectedIndex);
        again.Close();
    }

    [AvaloniaFact]
    public void A_change_of_area_is_seen_on_the_output_at_once()
    {
        using var program = new ProgramTests.TestProgram();
        var window = OpenSettings(program);
        // The pattern turns the output on.
        Click(window, Named<Button>(window, "TestPatternButton"));
        var output = Output(program)!;
        Assert.True(output.IsVisible);
        Assert.True(output.TestPattern!.IsVisible);

        Click(window, Named<CheckBox>(window, "AreaOn"));
        Type(window, "AreaWidth", "1152");
        Press(window, PhysicalKey.Enter);
        Type(window, "AreaHeight", "768");
        Press(window, PhysicalKey.Enter);

        Assert.Equal(new Size(1152, 768), Picture(output).Bounds.Size);
        Assert.Equal(1152, output.TestPattern.PixelWidth);
        Assert.Equal(768, output.TestPattern.PixelHeight);

        Click(window, Named<CheckBox>(window, "AreaOn"));
        Assert.Equal(new Size(1920, 1080), Picture(output).Bounds.Size);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData("button")]
    [InlineData("escape")]
    [InlineData("close box")]
    [InlineData("enter")]
    [InlineData("pattern button")]
    public void The_pattern_goes_away_however_the_settings_close(string how)
    {
        using var program = new ProgramTests.TestProgram();
        var vm = Vm(program);
        var window = OpenSettings(program);
        var button = Named<Button>(window, "TestPatternButton");
        var show = (string)button.Content!;

        Click(window, button);
        Assert.True(vm.IsTestPatternShown);
        Assert.NotEqual(show, button.Content);
        Assert.True(Output(program)!.TestPattern!.IsVisible);

        switch (how)
        {
            case "button":
                Click(window, window.GetVisualDescendants().OfType<Button>().Single(b => b.IsCancel));
                break;
            case "escape":
                DialogKeyTests.Hit(window, PhysicalKey.Escape);
                break;
            case "close box":
                window.Close();
                break;
            case "enter":
                Named<RadioButton>(window, "ScreensPill").Focus();
                DialogKeyTests.Hit(window, PhysicalKey.Enter);
                break;
            default:
                Click(window, button);
                Assert.Equal(show, button.Content);
                window.Close();
                break;
        }

        Dispatcher.UIThread.RunJobs();
        Assert.Null(program.Services.GetRequiredService<SettingsDialog>().Window);
        Assert.False(vm.IsTestPatternShown);
        Assert.False(OutputAreaSettings.IsTestPatternShown);
        // It turned the output on: the output goes off again with it.
        Assert.False(vm.IsProjecting);
    }

    [AvaloniaFact]
    public void The_stage_screen_has_its_own_area()
    {
        using var program = new ProgramTests.TestProgram();
        var vm = Vm(program);
        program.Screens.Set(
            program.Screens.GetDisplays()[0], program.Screens.GetDisplays()[1],
            new DisplayInfo("Atril", 4800, 0, 1280, 720, IsPrimary: false));
        vm.RefreshDisplaysCommand.Execute(null);
        vm.SelectedStageDisplay = vm.StageDisplays.Single(d => d.Info.DeviceName == "Atril");
        var window = OpenSettings(program);
        Assert.True(Named<Control>(window, "AreaTargetRow").IsVisible);

        Named<ComboBox>(window, "AreaTarget").SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();
        Click(window, Named<CheckBox>(window, "AreaOn"));
        Assert.Equal("1280", Named<TextBox>(window, "AreaWidth").Text);
        Type(window, "AreaWidth", "960");
        Press(window, PhysicalKey.Enter);
        Assert.Equal(960, vm.OutputAreaWidth);

        Named<ComboBox>(window, "AreaTarget").SelectedIndex = 0;
        Dispatcher.UIThread.RunJobs();
        Assert.False(Named<CheckBox>(window, "AreaOn").IsChecked);
        Assert.Equal("1920", Named<TextBox>(window, "AreaWidth").Text);
        window.Close();
    }

    [AvaloniaFact]
    public void The_two_boxes_of_the_songs_add_their_slides_and_stay_ticked()
    {
        using var program = new ProgramTests.TestProgram();
        var vm = Vm(program);
        var song = new Song { Title = "Prueba", Artist = "Autor" };
        song.Sections.Add(new SongSection { Label = "Estrofa", Text = "Primera línea" });
        program.Services.GetRequiredService<ISongRepository>().Save(song);
        vm.SearchText = "Prueba";
        vm.SelectedSong = vm.Songs.Single();
        var slides = vm.Slides.Count;

        var window = OpenSettings(program, "SongsPill");
        Click(window, Named<CheckBox>(window, "SongTitleBox"));
        Assert.True(vm.SongTitleSlide);
        Assert.Equal(slides + 1, vm.Slides.Count);
        Click(window, Named<CheckBox>(window, "SongEndBox"));
        Assert.True(vm.SongEndSlide);
        Assert.Equal(slides + 2, vm.Slides.Count);
        window.Close();

        var settings = program.Services.GetRequiredService<ISettingsStore>();
        Assert.Equal(SongExtraSlides.Store(true), settings.Get(SongExtraSlides.TitleKey));
        Assert.Equal(SongExtraSlides.Store(true), settings.Get(SongExtraSlides.EndKey));

        var again = OpenSettings(program, "SongsPill");
        Assert.True(Named<CheckBox>(again, "SongTitleBox").IsChecked);
        Assert.True(Named<CheckBox>(again, "SongEndBox").IsChecked);
        Click(again, Named<CheckBox>(again, "SongTitleBox"));
        Assert.False(vm.SongTitleSlide);
        Assert.Equal(slides + 1, vm.Slides.Count);
        again.Close();
    }

    [AvaloniaFact]
    public void The_bar_says_detenida_while_the_countdown_waits_for_the_output()
    {
        using var program = new ProgramTests.TestProgram();
        var presentation = program.Services.GetRequiredService<IPresentationService>();
        var window = new MainWindow { DataContext = Vm(program), Width = 1366, Height = 768 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var word = window.FindControl<TextBlock>("CountdownHeldText")!;

        presentation.SetCountdownOutputs(outputOn: false, streamsCountdown: false);
        presentation.StartCountdown(Countdown.ForMinutes(5, DateTimeOffset.Now, "Empezamos en", "Ya"));
        Dispatcher.UIThread.RunJobs();
        Assert.True(word.IsEffectivelyVisible);
        Assert.Equal("detenida", word.Text);
        Assert.Equal(Vm(program).CountdownPlaceText, ToolTip.GetTip(word));

        presentation.SetCountdownOutputs(outputOn: true, streamsCountdown: false);
        Dispatcher.UIThread.RunJobs();
        Assert.False(word.IsEffectivelyVisible);
        window.Close();
    }
}
