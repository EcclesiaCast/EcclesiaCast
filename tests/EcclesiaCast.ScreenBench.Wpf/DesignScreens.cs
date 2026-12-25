using System.Windows;
using System.Windows.Controls.Primitives;
using EcclesiaCast.App.Services;
using EcclesiaCast.App.Views;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;
using Sample = EcclesiaCast.ScreenSamples.LibrarySamples.Sample;

namespace EcclesiaCast.ScreenBench.Wpf;

/// <summary>
/// The screens of design (batch 17a): the colour picker, the themes, the media
/// and the logos, with the sample data both benches share (DesignSamples).
/// Nothing here runs the dispatcher (see Program.Main): what waits for the
/// window to load is told by hand that it loaded.
/// </summary>
internal static class DesignScreens
{
    /// <summary>What the system's title bar takes from a window of fixed height.</summary>
    private const double TitleBar = 39;

    public static IEnumerable<(string Name, Func<FrameworkElement> Make, double Width)> All()
    {
        yield return ("selector-color", () => ColorPicker(transparent: false, fine: false), 360);
        yield return ("selector-color-ajuste-fino", () => ColorPicker(transparent: true, fine: true), 360);

        yield return ("temas", () => Themes(0), 1240);
        yield return ("temas-sombra", () => Themes(1), 1240);
        yield return ("temas-fondo", () => Themes(2), 1240);
        yield return ("temas-leyenda", () => Themes(3), 1240);
        yield return ("temas-transicion", () => Themes(4), 1240);
        yield return ("temas-biblia", () => Themes(5, row: "Biblia"), 1240);
        yield return ("temas-cancion", () => Themes(0, forSong: true), 1240);

        yield return ("medio-imagen", () => Inspector(DesignSamples.Image()), 820);
        yield return ("medio-video", () => Inspector(DesignSamples.Video()), 820);

        yield return ("pestana-regla", () => TakeAuto(new MediaTabRuleWindow("Fondos", MediaTabRule.Default)), 880);
        yield return ("pestana-regla-pasar", () => TakeAuto(new MediaTabRuleWindow(
            "Anuncios", new MediaTabRule(MediaTabMode.Foreground, true, false, MediaSlideshow.Random, 8))), 880);
        yield return ("pestana-regla-carrusel", () => TakeAuto(new MediaTabRuleWindow(
            "Carrusel", DesignSamples.CarouselRule)), 880);

        yield return ("logos-imagen", () => Logos(textFirst: false), 900);
        yield return ("logos-texto", () => Logos(textFirst: true), 900);
    }

    private static FrameworkElement TakeAuto(Window window) => DialogScreens.Take(window);

    private static FrameworkElement ColorPicker(bool transparent, bool fine)
    {
        ColorPickerHelper.Settings = DesignSamples.SettingsWithRecentColors();
        var window = new ColorPickerWindow(DesignSamples.PickedColor, transparent);
        if (fine)
            ((ToggleButton)window.FindName("FineToggle")).IsChecked = true;
        return DialogScreens.Take(window);
    }

    internal static FrameworkElement Themes(
        int section, string? row = null, bool forSong = false, Core.Presentation.SlideCanvas? canvas = null)
    {
        var (themes, settings, songs) = DesignSamples.ThemeLibrary();
        var viewModel = new ThemeManagerViewModel(
            themes, settings, songs, Sample.Of<IUiDispatcher>(), Sample.Of<IDialogs>(),
            Sample.Of<ITextPrompt>(), Sample.Of<IColorPicker>(),
            forSong ? DesignSamples.ThemeSong(songs) : null);
        if (row is not null)
            viewModel.SelectedRow = viewModel.Rows.First(r => r.Name == row);
        var window = new ThemeManagerWindow(viewModel, canvas ?? Core.Presentation.SlideCanvas.Design, keepShape: null);
        // Never shown, so it is told it loaded: it puts the text box in place.
        window.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
        viewModel.SectionIndex = section;
        return LibraryScreens.Take(window, 790 - TitleBar);
    }

    private static FrameworkElement Inspector(MediaItem item) =>
        DialogScreens.Take(new MediaInspectorWindow(new MediaInspectorViewModel(
            item, DesignSamples.Categories, DesignSamples.Library(), Sample.Of<IColorPicker>(),
            Sample.Of<IShell>()), _ => 0));

    private static FrameworkElement Logos(bool textFirst)
    {
        var viewModel = new LogoManagerViewModel(
            DesignSamples.Logos(textFirst), Sample.Of<IThumbnailer>(), Sample.Of<IColorPicker>(),
            Sample.Of<IFontCatalog>(("InstalledFamilies", (IReadOnlyList<string>)["Arial", "Segoe UI"])),
            Sample.Of<IUiTimerFactory>(("Create", Sample.Of<IUiTimer>())), Sample.Of<IDialogs>());
        return LibraryScreens.Take(new LogoManagerWindow(viewModel), 640 - TitleBar);
    }
}
