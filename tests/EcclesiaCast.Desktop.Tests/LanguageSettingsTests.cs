using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The language of the program is chosen in Ajustes → General and is used the
/// next time the program opens (docs/plan-idiomas.md, section 3). The
/// pictures go to artifacts/pantallas: «ajustes-general» is the one Alexis
/// approves.
/// </summary>
[Collection("Programa")]
public sealed class LanguageSettingsTests
{
    /// <summary>The program in another language until disposed; then Spanish again.</summary>
    internal sealed class InLanguage : IDisposable
    {
        private readonly CultureInfo? _default = CultureInfo.DefaultThreadCurrentUICulture;
        private readonly CultureInfo _current = CultureInfo.CurrentUICulture;

        public InLanguage(string code) => UiLanguage.Apply(code);

        public void Dispose()
        {
            UiLanguage.Apply(UiLanguage.Spanish);
            CultureInfo.DefaultThreadCurrentUICulture = _default;
            CultureInfo.CurrentUICulture = _current;
        }
    }

    private static Views.SettingsWindow NewSettings(ProgramTests.TestProgram program) =>
        new(new SettingsViewModel(
                program.Services.GetRequiredService<MainViewModel>(),
                program.Services.GetRequiredService<Presentation.Platform.IPlatformInfo>(),
                program.Services.GetRequiredService<ISettingsStore>()),
            program.Services.GetRequiredService<UiModeChoice>(),
            program.Services.GetRequiredService<IColorPicker>(),
            program.Services.GetRequiredService<MenuDialogs>());

    private static T Named<T>(Window window, string name) where T : Control => window.FindControl<T>(name)!;

    [AvaloniaFact]
    public void The_language_is_chosen_in_general_and_waits_for_the_next_opening()
    {
        using var program = new ProgramTests.TestProgram();
        var settings = program.Services.GetRequiredService<ISettingsStore>();

        // It opens on General, with the language the program is in.
        var window = NewSettings(program);
        Assert.True(Named<RadioButton>(window, "GeneralPill").IsChecked);
        Assert.Equal("General", Named<RadioButton>(window, "GeneralPill").Content);
        var list = Named<ComboBox>(window, "LanguageList");
        Assert.Equal(["Español", "Português (Brasil)", "English", "Italiano"],
            list.Items.Cast<UiLanguageOption>().Select(l => l.Name));
        Assert.Equal("es", ((UiLanguageOption)list.SelectedItem!).Code);
        Assert.False(Named<Border>(window, "LanguageRestart").IsVisible);
        ScreenBenchTests.DrawWindow(window, "ajustes-general", 480 - 39);

        // Choosing Portuguese saves it and says when it is seen; nothing changes now.
        window = NewSettings(program);
        list = Named<ComboBox>(window, "LanguageList");
        list.SelectedItem = list.Items.Cast<UiLanguageOption>().Single(l => l.Code == "pt-BR");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("pt-BR", settings.Get(UiLanguage.SettingKey));
        Assert.True(Named<Border>(window, "LanguageRestart").IsVisible);
        Assert.Equal("General", Named<RadioButton>(window, "GeneralPill").Content);
        ScreenBenchTests.DrawWindow(window, "ajustes-general-elegido", 480 - 39);

        // The next opening reads it, and the window is in Portuguese.
        using (new InLanguage(UiLanguage.Spanish))
        {
            Assert.Equal("pt-BR", UiLanguage.ApplyAtStart(settings));
            window = NewSettings(program);
            Assert.Equal("Geral", Named<RadioButton>(window, "GeneralPill").Content);
            Assert.Equal("pt-BR", ((UiLanguageOption)Named<ComboBox>(window, "LanguageList").SelectedItem!).Code);
            Assert.False(Named<Border>(window, "LanguageRestart").IsVisible);
            ScreenBenchTests.DrawWindow(window, "ajustes-general-pt", 480 - 39);
        }

        Assert.Equal("es", UiLanguage.Current);
        Assert.Equal("General", TextLookup.Get("Ajustes.General"));
    }

    /// <summary>
    /// The pseudo-language: every text taken to Textos.resx comes out between
    /// [ ] and longer; what is still written by hand comes out as it is.
    /// </summary>
    [AvaloniaFact]
    public void The_settings_are_drawn_in_the_pseudo_language()
    {
        using var program = new ProgramTests.TestProgram();
        using var pseudo = new InLanguage(UiLanguage.Pseudo);

        var window = NewSettings(program);
        Assert.Equal("[Ĝëñëŕãľ ~~~]", Named<RadioButton>(window, "GeneralPill").Content);
        Assert.Equal("[Pãñţãľľãš ~~~]", Named<RadioButton>(window, "ScreensPill").Content);
        ScreenBenchTests.DrawWindow(window, "ajustes-general-pseudo", 480 - 39);
    }

    [Fact]
    public void A_key_that_does_not_exist_shows_itself() =>
        Assert.Equal("⟦Ajustes.NoExiste⟧", TextLookup.Get("Ajustes.NoExiste"));
}
