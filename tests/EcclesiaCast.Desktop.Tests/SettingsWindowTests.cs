using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// «Ajustes» (batch 16) over the real program, with a temporary library: it
/// needs the whole main view model.
/// </summary>
[Collection("Programa")]
public sealed class SettingsWindowTests
{
    private static Views.SettingsWindow OpenSettings(ProgramTests.TestProgram program)
    {
        var dialog = program.Services.GetRequiredService<SettingsDialog>();
        dialog.Show();
        Dispatcher.UIThread.RunJobs();
        return dialog.Window!;
    }

    private static T Named<T>(Window window, string name) where T : Control => window.FindControl<T>(name)!;

    private static void Choose(Window window, string pill)
    {
        Named<RadioButton>(window, pill).IsChecked = true;
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaTheory]
    [InlineData("ScreensPill", "ajustes")]
    [InlineData("VideosPill", "ajustes-videos")]
    [InlineData("UpdatesPill", "ajustes-contador")]
    [InlineData("ShortcutsPill", "ajustes-atajos")]
    [InlineData("ScreensPill", "ajustes-led")]
    [InlineData("SongsPill", "ajustes-canciones")]
    public void The_settings_are_drawn(string pill, string name)
    {
        using var program = new ProgramTests.TestProgram();
        var settings = program.Services.GetRequiredService<SettingsDialog>();
        var vm = program.Services.GetRequiredService<MainViewModel>();
        if (name == "ajustes-videos")
        {
            // With the flat colour chosen, so its sample is in the picture.
            vm.NewVideoFitIndex = (int)Core.Media.NewVideoFitMode.Color;
            vm.NewVideoFitColor = "#1E3A5F";
        }

        if (name == "ajustes-led")
        {
            vm.SelectedStageDisplay = vm.StageDisplays.First(d => d.Info.DeviceName != vm.SelectedDisplay!.Info.DeviceName);
            vm.IsOutputAreaOn = true;
            vm.OutputAreaWidth = 1152;
            vm.OutputAreaHeight = 768;
        }
        else if (name == "ajustes-canciones")
        {
            vm.SongTitleSlide = true;
        }

        var window = new Views.SettingsWindow(
            new SettingsViewModel(vm, program.Services.GetRequiredService<Presentation.Platform.IPlatformInfo>(),
                program.Services.GetRequiredService<ISettingsStore>()),
            program.Services.GetRequiredService<UiModeChoice>(),
            program.Services.GetRequiredService<IColorPicker>(),
            program.Services.GetRequiredService<MenuDialogs>());
        Named<RadioButton>(window, pill).IsChecked = true;

        // Tall enough for the whole of «Pantalla LED», under the two screens.
        ScreenBenchTests.DrawWindow(window, name, name == "ajustes-led" ? 1040 : 480 - 39);
        Assert.Null(settings.Window);
    }

    [AvaloniaFact]
    public void There_is_only_one_and_it_opens_again_after_closing()
    {
        using var program = new ProgramTests.TestProgram();
        var dialog = program.Services.GetRequiredService<SettingsDialog>();
        var first = OpenSettings(program);
        try
        {
            dialog.Show();
            Assert.Same(first, dialog.Window);
        }
        finally
        {
            first.Close();
        }

        Assert.Null(dialog.Window);
        var second = OpenSettings(program);
        Assert.NotSame(first, second);
        second.Close();
    }

    [AvaloniaTheory]
    [InlineData(PhysicalKey.Enter, null)]
    [InlineData(PhysicalKey.Escape, null)]
    [InlineData(PhysicalKey.Enter, "ScreensPill")]
    // A closed list of the section it opens on (General since batch I1).
    [InlineData(PhysicalKey.Enter, "LanguageList")]
    [InlineData(PhysicalKey.Escape, "ScreensPill")]
    public void Enter_and_escape_close_the_settings(PhysicalKey key, string? focused)
    {
        using var program = new ProgramTests.TestProgram();
        var window = OpenSettings(program);
        var closed = false;
        window.Closed += (_, _) => closed = true;
        if (focused is not null)
        {
            Assert.True(Named<Control>(window, focused).Focus());
            Dispatcher.UIThread.RunJobs();
        }

        DialogKeyTests.Hit(window, key);

        Assert.True(closed);
    }

    /// <summary>«Color de fondo…» opens the program's colour picker (batch 17a) and keeps what is picked.</summary>
    [AvaloniaFact]
    public void The_background_colour_of_new_videos_is_picked_in_the_colour_picker()
    {
        using var program = new ProgramTests.TestProgram();
        var vm = program.Services.GetRequiredService<MainViewModel>();
        vm.NewVideoFitIndex = (int)Core.Media.NewVideoFitMode.Color;
        var window = OpenSettings(program);
        Choose(window, "VideosPill");
        var opened = 0;
        using var watch = Avalonia.Controls.Window.WindowOpenedEvent.AddClassHandler<Views.ColorPickerWindow>(
            (picker, _) =>
            {
                opened++;
                Dispatcher.UIThread.Post(() =>
                {
                    picker.FindControl<TextBox>("HexBox")!.Text = "#123456";
                    Dispatcher.UIThread.RunJobs();
                    DialogWindowTests.Press(picker, "Aceptar");
                });
            });

        // The click waits for the picker, as it does on screen.
        DialogWindowTests.Press(window, "Color de fondo…");

        Assert.Equal(1, opened);
        Assert.Equal("#123456", vm.NewVideoFitColor);
        window.Close();
    }

    [AvaloniaFact]
    public void What_is_changed_in_the_settings_reaches_the_program()
    {
        using var program = new ProgramTests.TestProgram();
        var vm = program.Services.GetRequiredService<MainViewModel>();
        var window = OpenSettings(program);

        // The Avalonia program updates itself only on a Mac (batch 25);
        // elsewhere only the count of use is left.
        Assert.Equal(OperatingSystem.IsMacOS(), Named<StackPanel>(window, "UpdateCheck").IsVisible);
        Assert.Equal(OperatingSystem.IsMacOS() ? "Actualizaciones" : "Contador de uso",
            Named<RadioButton>(window, "UpdatesPill").Content);
        Assert.False(Named<RadioButton>(window, "ListeningPill").IsVisible);

        Choose(window, "PerformancePill");
        Named<CheckBox>(window, "LowPerformanceBox").IsChecked = true;
        Assert.True(vm.IsLowPerformance);

        Choose(window, "UpdatesPill");
        Named<CheckBox>(window, "UsageCountBox").IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Named<TextBox>(window, "ChurchName").Text = "Iglesia de prueba";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Iglesia de prueba", vm.UsageChurchName);

        Choose(window, "LookPill");
        var advanced = Named<RadioButton>(window, "AdvancedRadio");
        advanced.IsChecked = true;
        advanced.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.True(program.Services.GetRequiredService<UiModeChoice>().IsAdvanced);
        Assert.True(new MainWindowSettings(program.Services.GetRequiredService<ISettingsStore>()).ReadAdvancedUi());
        Assert.Equal(false, Avalonia.Application.Current!.Resources["LearningHintVisible"]);

        program.Services.GetRequiredService<UiModeChoice>().Set(advanced: false);
        window.Close();
    }
}
