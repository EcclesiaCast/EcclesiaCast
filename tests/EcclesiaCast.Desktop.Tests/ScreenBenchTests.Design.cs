using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;
using Sample = EcclesiaCast.ScreenSamples.LibrarySamples.Sample;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The screens of design (batch 17a), with the sample data the two benches
/// share (DesignSamples). The names are those of DesignScreens in the WPF bench.
/// </summary>
public sealed partial class ScreenBenchTests
{
    [AvaloniaTheory]
    [InlineData("selector-color", false, false)]
    [InlineData("selector-color-ajuste-fino", true, true)]
    public void The_colour_picker_is_drawn(string name, bool transparent, bool fine)
    {
        var window = new ColorPickerWindow(
            DesignSamples.SettingsWithRecentColors(), DesignSamples.PickedColor, transparent);
        window.FindControl<ToggleButton>("FineToggle")!.IsChecked = fine;

        Assert.Equal(360, DrawWindow(window, name).Width);
    }

    [AvaloniaTheory]
    [InlineData("fondo-color", false)]
    [InlineData("fondo-degrade", true)]
    public void The_background_picker_is_drawn(string name, bool gradient)
    {
        var current = gradient
            ? new Core.Themes.BackgroundFill("#3B1F5C", "#B45309", 45)
            : new Core.Themes.BackgroundFill("#14532D");
        var window = new BackgroundFillWindow("la canción «Santo»", current, "#FFFFFF");

        Assert.Equal(920, DrawWindow(window, name).Width);
    }

    [AvaloniaTheory]
    [InlineData("temas", 0, null, false)]
    [InlineData("temas-sombra", 1, null, false)]
    [InlineData("temas-fondo", 2, null, false)]
    [InlineData("temas-leyenda", 3, null, false)]
    [InlineData("temas-transicion", 4, null, false)]
    [InlineData("temas-biblia", 5, "Biblia", false)]
    [InlineData("temas-cancion", 0, null, true)]
    public void The_theme_editor_is_drawn(string name, int section, string? row, bool forSong)
    {
        var (window, viewModel) = ThemeEditorSample.Make(forSong);
        if (row is not null)
            viewModel.SelectedRow = viewModel.Rows.First(r => r.Name == row);
        viewModel.SectionIndex = section;

        Assert.Equal(1240, DrawWindow(window, name, 790 - 39).Width);
    }

    [AvaloniaTheory]
    [InlineData("medio-imagen", false)]
    [InlineData("medio-video", true)]
    public void The_properties_of_a_media_are_drawn(string name, bool video)
    {
        var window = MediaInspectorSample.Make(video ? DesignSamples.Video() : DesignSamples.Image());

        Assert.Equal(820, DrawWindow(window, name).Width);
    }

    [AvaloniaTheory]
    [InlineData("pestana-regla", 0)]
    [InlineData("pestana-regla-pasar", 1)]
    [InlineData("pestana-regla-carrusel", 2)]
    public void The_rule_of_a_media_tab_is_drawn(string name, int sample)
    {
        var window = sample switch
        {
            1 => new MediaTabRuleWindow(
                "Anuncios", new MediaTabRule(MediaTabMode.Foreground, true, false, MediaSlideshow.Random, 8)),
            // Batch 28j: the brightness and the animation of the carrusel.
            2 => new MediaTabRuleWindow("Carrusel", ScreenSamples.DesignSamples.CarouselRule),
            _ => new MediaTabRuleWindow("Fondos", MediaTabRule.Default),
        };

        Assert.Equal(880, DrawWindow(window, name).Width);
    }

    [AvaloniaTheory]
    [InlineData("logos-imagen", false)]
    [InlineData("logos-texto", true)]
    public void The_logos_are_drawn(string name, bool textFirst)
    {
        var window = LogoSample.Make(DesignSamples.Logos(textFirst));

        Assert.Equal(900, DrawWindow(window, name, 640 - 39).Width);
    }
}

/// <summary>The logos window over a library of logos, with services that answer nothing.</summary>
internal static class LogoSample
{
    public static LogoManagerWindow Make(
        ILogoRepository logos, IUiTimer? timer = null, IDialogs? dialogs = null, IColorPicker? colorPicker = null)
    {
        var fonts = Sample.Of<IFontCatalog>(
            ("InstalledFamilies", (IReadOnlyList<string>)["Arial", "Segoe UI"]));
        var timers = Sample.Of<IUiTimerFactory>(("Create", timer ?? Sample.Of<IUiTimer>()));
        return new LogoManagerWindow(new LogoManagerViewModel(
            logos, Sample.Of<IThumbnailer>(), colorPicker ?? Sample.Of<IColorPicker>(), fonts, timers,
            dialogs ?? Sample.Of<IDialogs>()));
    }
}

/// <summary>The media properties over the sample library.</summary>
internal static class MediaInspectorSample
{
    public static MediaInspectorWindow Make(
        MediaItem item, IColorPicker? colorPicker = null, IShell? shell = null,
        Func<string, int>? tabBrightness = null) =>
        new(new MediaInspectorViewModel(
            item, DesignSamples.Categories, DesignSamples.Library(),
            colorPicker ?? Sample.Of<IColorPicker>(), shell ?? Sample.Of<IShell>()), tabBrightness ?? (_ => 0));
}

/// <summary>The theme editor over the sample themes, with services that answer nothing.</summary>
internal static class ThemeEditorSample
{
    public static (ThemeManagerWindow Window, ThemeManagerViewModel ViewModel) Make(
        bool forSong = false, IUiDispatcher? dispatcher = null)
    {
        var (themes, settings, songs) = DesignSamples.ThemeLibrary();
        var viewModel = new ThemeManagerViewModel(
            themes, settings, songs, dispatcher ?? Sample.Of<IUiDispatcher>(), Sample.Of<IDialogs>(),
            Sample.Of<ITextPrompt>(), Sample.Of<IColorPicker>(),
            forSong ? DesignSamples.ThemeSong(songs) : null);
        var fonts = Sample.Of<IFontCatalog>(
            ("InstalledFamilies", (IReadOnlyList<string>)["Arial", "Segoe UI"]));
        return (new ThemeManagerWindow(viewModel, fonts), viewModel);
    }
}
