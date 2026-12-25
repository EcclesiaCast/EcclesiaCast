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

    /// <summary>Writes over what the box has, as <see cref="Type"/>, also when it is nothing.</summary>
    private static void Write(Window window, string name, string text)
    {
        if (text.Length > 0)
        {
            Type(window, name, text);
            return;
        }

        var box = Named<TextBox>(window, name);
        box.Focus();
        box.SelectAll();
        Press(window, PhysicalKey.Delete);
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

    /// <summary>
    /// The projector unplugged with the pattern on turns the output off, and
    /// nothing turns it on again by itself; in another mode it is still the
    /// pattern's. Only what the operator projects keeps it.
    /// </summary>
    [AvaloniaTheory]
    [InlineData("another mode", false)]
    [InlineData("unplugged", false)]
    [InlineData("unplugged and projected again", true)]
    public void The_pattern_and_a_projector_that_comes_and_goes(string what, bool staysOn)
    {
        using var program = new ProgramTests.TestProgram();
        var vm = Vm(program);
        var all = program.Screens.GetDisplays().ToArray();
        var projector = vm.SelectedDisplay!.Info;
        var window = OpenSettings(program);
        Click(window, Named<Button>(window, "TestPatternButton"));
        Assert.True(vm.IsProjecting);

        if (what == "another mode")
        {
            program.Screens.Set([.. all.Select(d => d == projector ? d with { Width = 1280, Height = 720 } : d)]);
            Dispatcher.UIThread.RunJobs();
            Assert.True(vm.IsProjecting);
        }
        else
        {
            program.Screens.Set([.. all.Where(d => d != projector)]);
            Dispatcher.UIThread.RunJobs();
            Assert.False(vm.IsProjecting);
            program.Screens.Set(all);
            Dispatcher.UIThread.RunJobs();
            Assert.False(vm.IsProjecting);
            Assert.Equal(projector, vm.SelectedDisplay?.Info);
            if (staysOn)
                vm.ToggleBlackCommand.Execute(null);
        }

        window.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.False(vm.IsTestPatternShown);
        Assert.Equal(staysOn, vm.IsProjecting);
    }

    /// <summary>
    /// The progress bar of the window follows the video by itself, also into a
    /// shorter one (the bar corrects its own value then): only a hand on it is a use.
    /// </summary>
    [AvaloniaFact]
    public void The_progress_bar_keeps_the_output_on_only_when_the_operator_moves_it()
    {
        using var open = new MainWindowTests.OpenWindow(video: true);
        var vm = open.Vm;
        var bar = open.Window.GetVisualDescendants().OfType<Slider>().First(s => s.Name == "TransportProgress");
        var tick = typeof(MainViewModel).GetMethod("OnPlaybackTick", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        try
        {
            vm.HideOutputCommand.Execute(null); // the sample is projecting
            vm.IsTestPatternShown = true;
            Assert.True(vm.IsProjecting);
            Assert.Equal(42, bar.Value);
            tick.Invoke(vm, [null, EventArgs.Empty]); // no video any more: 42 of 190 becomes 0 of 0.001
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, bar.Value);
            vm.IsTestPatternShown = false;
            Assert.False(vm.IsProjecting);

            vm.IsTestPatternShown = true;
            bar.Value = bar.Maximum;
            vm.IsTestPatternShown = false;
            Assert.True(vm.IsProjecting);
        }
        finally
        {
            vm.IsTestPatternShown = false;
        }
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

    /// <summary>What is no number is left out, and one out of the screen comes back as the closest that fits.</summary>
    [AvaloniaTheory]
    [InlineData("", 1152)]
    [InlineData("abc", 1152)]
    [InlineData("12.5", 1152)]
    [InlineData("0", OutputArea.MinSide)]
    [InlineData("-5", OutputArea.MinSide)]
    [InlineData("99999", 1920)]
    public void A_wrong_number_never_stays_in_the_box(string typed, int taken)
    {
        using var program = new ProgramTests.TestProgram();
        var vm = Vm(program);
        var window = OpenSettings(program);
        Click(window, Named<CheckBox>(window, "AreaOn"));

        foreach (var enter in new[] { true, false })
        {
            vm.OutputAreaWidth = 1152;
            Write(window, "AreaWidth", typed);
            if (enter)
                Press(window, PhysicalKey.Enter);
            else
                Named<TextBox>(window, "AreaX").Focus();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(taken, vm.OutputAreaWidth);
            Assert.Equal(taken.ToString(), Named<TextBox>(window, "AreaWidth").Text);
            Assert.False(DataValidationErrors.GetHasErrors(Named<TextBox>(window, "AreaWidth")));
        }

        window.Close();
    }

    /// <summary>
    /// The output changes (or its cable is pulled) with a number half written:
    /// it is not written on the one that comes in its place, nor does its area go on.
    /// </summary>
    [AvaloniaTheory]
    [InlineData("500", false)]
    [InlineData("500", true)]
    [InlineData(null, false)] // the box has the focus, nothing written
    public void A_half_written_number_never_goes_to_another_output(string? typed, bool unplugged)
    {
        using var program = new ProgramTests.TestProgram();
        var vm = Vm(program);
        var (laptop, projector) = (program.Screens.GetDisplays()[0], program.Screens.GetDisplays()[1]);
        var other = new DisplayInfo("Otra", 4800, 0, projector.Width, projector.Height, IsPrimary: false);
        program.Screens.Set(laptop, projector, other);
        vm.RefreshDisplaysCommand.Execute(null);
        vm.SelectedDisplay = vm.Displays.Single(d => d.Info.DeviceName == projector.DeviceName);
        var window = OpenSettings(program);
        Click(window, Named<CheckBox>(window, "AreaOn"));
        Named<TextBox>(window, "AreaWidth").Focus();
        if (typed is not null)
            Write(window, "AreaWidth", typed);
        Assert.True(Named<TextBox>(window, "AreaWidth").IsFocused);

        if (unplugged)
        {
            program.Screens.Set(laptop, other);
            vm.RefreshDisplaysCommand.Execute(null);
        }
        else
        {
            vm.SelectedDisplay = vm.Displays.Single(d => d.Info.DeviceName == "Otra");
        }

        Dispatcher.UIThread.RunJobs();
        Assert.NotEqual(projector.DeviceName, vm.SelectedDisplay?.Info.DeviceName);
        Assert.False(vm.IsOutputAreaOn);
        Assert.Null(OutputAreaSettings.Saved(other));
        Assert.Null(OutputAreaSettings.Saved(laptop));
        Assert.Equal(1920, OutputAreaSettings.Saved(projector)!.Value.Width);
        window.Close();
        Assert.Null(OutputAreaSettings.Saved(other));
    }

    /// <summary>As in WPF: only Enter, or leaving the box, takes a number.</summary>
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_half_written_number_goes_when_the_window_closes(bool escape)
    {
        using var program = new ProgramTests.TestProgram();
        var vm = Vm(program);
        var window = OpenSettings(program);
        Click(window, Named<CheckBox>(window, "AreaOn"));
        Write(window, "AreaWidth", "777");
        Assert.True(Named<TextBox>(window, "AreaWidth").IsFocused);

        if (escape)
            DialogKeyTests.Hit(window, PhysicalKey.Escape);
        else
            window.Close();
        Dispatcher.UIThread.RunJobs();

        Assert.Null(program.Services.GetRequiredService<SettingsDialog>().Window);
        Assert.Equal(1920, vm.OutputAreaWidth);
    }

    /// <summary>«Otro lugar» is only for numbers written by hand: picked, the list goes back to the real place.</summary>
    [AvaloniaFact]
    public void The_other_place_cannot_be_picked_from_the_list()
    {
        using var program = new ProgramTests.TestProgram();
        var vm = Vm(program);
        var window = OpenSettings(program);
        Click(window, Named<CheckBox>(window, "AreaOn"));
        vm.OutputAreaWidth = 1152;
        var anchor = Named<ComboBox>(window, "AreaAnchor");
        anchor.SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();

        anchor.SelectedIndex = 9;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(1, vm.OutputAreaAnchor);
        Assert.Equal(1, anchor.SelectedIndex);
        window.Close();
    }

    /// <summary>The operator's window closes with «Ajustes» open and the pattern up: both go.</summary>
    [AvaloniaFact]
    public void The_pattern_goes_away_with_the_program()
    {
        using var program = new ProgramTests.TestProgram();
        var vm = Vm(program);
        var main = new MainWindow { DataContext = vm };
        main.Show();
        Dispatcher.UIThread.RunJobs();
        var settings = new SettingsWindow(
            new SettingsViewModel(vm, program.Services.GetRequiredService<Presentation.Platform.IPlatformInfo>(),
                program.Services.GetRequiredService<ISettingsStore>()),
            program.Services.GetRequiredService<UiModeChoice>(),
            program.Services.GetRequiredService<IColorPicker>(),
            program.Services.GetRequiredService<MenuDialogs>());
        settings.Show(main);
        Dispatcher.UIThread.RunJobs();
        vm.IsTestPatternShown = true;
        Assert.True(vm.IsProjecting);

        main.Close();
        Dispatcher.UIThread.RunJobs();

        Assert.False(settings.IsVisible);
        Assert.False(vm.IsTestPatternShown);
        Assert.False(vm.IsProjecting);
    }

    /// <summary>
    /// The pattern never turns off an output that is in use: neither one that
    /// was on before it, nor one it turned on where a song was projected since.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Closing_the_settings_leaves_what_is_live_on_the_screen(bool liveBefore)
    {
        using var program = new ProgramTests.TestProgram();
        var vm = Vm(program);
        var song = new Song { Title = "Prueba", Artist = "Autor" };
        song.Sections.Add(new SongSection { Label = "Estrofa", Text = "Primera línea" });
        program.Services.GetRequiredService<ISongRepository>().Save(song);
        vm.SearchText = "Prueba";
        vm.SelectedSong = vm.Songs.Single();
        var presentation = program.Services.GetRequiredService<IPresentationService>();

        if (liveBefore)
            vm.ProjectSlideCommand.Execute(vm.Slides[0]);
        var window = OpenSettings(program);
        Click(window, Named<Button>(window, "TestPatternButton"));
        Assert.True(vm.IsTestPatternShown);
        if (!liveBefore)
            vm.ProjectSlideCommand.Execute(vm.Slides[0]);
        Dispatcher.UIThread.RunJobs();
        var live = presentation.CurrentSlide;
        Assert.NotNull(live);

        window.Close();
        Dispatcher.UIThread.RunJobs();

        Assert.False(vm.IsTestPatternShown);
        Assert.True(vm.IsProjecting);
        Assert.True(Output(program)!.IsVisible);
        Assert.False(Output(program)!.TestPattern?.IsVisible == true);
        Assert.Same(live, presentation.CurrentSlide);
        Assert.Equal(OutputState.Content, presentation.State);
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
