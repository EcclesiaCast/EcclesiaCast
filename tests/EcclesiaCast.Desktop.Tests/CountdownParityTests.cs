using System.Globalization;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Batch 28l: the countdown of the Mac takes its measures from
/// <see cref="CountdownLook"/> and its styles from <see cref="CountdownStyle"/>,
/// and WPF keeps its own numbers in its XAML (rule 11: WPF is not touched).
/// What WPF says is read from its source here, as in <see cref="TransitionParityTests"/>,
/// so a number changed on one side only fails.
/// </summary>
public sealed class CountdownParityTests
{
    [Fact]
    public void The_sizes_and_the_glow_are_the_ones_of_wpf()
    {
        var xaml = Wpf("Controls", "SlideView.xaml");
        var layer = Between(xaml, "x:Name=\"CountdownLayer\"", "<!-- Capa de negro -->");

        Assert.Contains($"FontSize=\"{N(CountdownLook.HeadingSize)}\"", layer, StringComparison.Ordinal);
        Assert.Contains($"FontSize=\"{N(CountdownLook.ClockSize)}\"", layer, StringComparison.Ordinal);
        Assert.Contains($"Margin=\"0,{N(CountdownLook.ClockTopMargin)},0,0\"", layer, StringComparison.Ordinal);
        Assert.Contains($"CornerRadius=\"{N(CountdownLook.PanelCorner)}\"", layer, StringComparison.Ordinal);
        Assert.Contains($"BlurRadius=\"{N(CountdownLook.HeadingGlowBlur)}\" ShadowDepth=\"0\" Opacity=\"{N(CountdownLook.HeadingGlowOpacity)}\"", layer, StringComparison.Ordinal);
        Assert.Contains($"BlurRadius=\"{N(CountdownLook.ClockGlowBlur)}\" ShadowDepth=\"0\" Opacity=\"{N(CountdownLook.ClockGlowOpacity)}\"", layer, StringComparison.Ordinal);
    }

    [Fact]
    public void The_screen_of_the_mac_has_the_same_numbers_in_its_xaml()
    {
        var wpf = Between(Wpf("Controls", "SlideView.xaml"), "x:Name=\"CountdownLayer\"", "<!-- Capa de negro -->");
        var mac = Between(Mac("Controls", "SlideView.axaml"), "x:Name=\"CountdownLayer\"", "<!-- Capa de negro -->");

        // The same size, weight, margin, corner and glow on each line.
        foreach (var piece in new[]
                 {
                     "FontSize=\"72\" FontWeight=\"Light\"", "FontSize=\"260\" FontWeight=\"SemiBold\"",
                     "CornerRadius=\"36\"", "Margin=\"0,10,0,0\"", "BlurRadius=\"18\"", "BlurRadius=\"26\"",
                 })
        {
            Assert.Contains(piece, wpf, StringComparison.Ordinal);
            Assert.Contains(piece, mac, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_style_is_applied_as_in_wpf()
    {
        var wpf = Method(Wpf("Controls", "SlideView.xaml.cs"), "private void ApplyCountdownStyle(");

        Assert.Contains("style = style.Normalized();", wpf, StringComparison.Ordinal);
        Assert.Contains("style.ClockBold ? FontWeights.SemiBold : FontWeights.Light", wpf, StringComparison.Ordinal);
        Assert.Contains("Color.FromArgb(0xB8, 0x0C, 0x10, 0x18)", wpf, StringComparison.Ordinal);
        Assert.Contains("#B80C1018", CountdownLook.PanelColor, StringComparison.Ordinal);
        Assert.Contains(
            $"new Thickness({N(CountdownLook.PanelPaddingSide)}, {N(CountdownLook.PanelPaddingTop)}, {N(CountdownLook.PanelPaddingSide)}, {N(CountdownLook.PanelPaddingBottom)})",
            wpf, StringComparison.Ordinal);
        Assert.Contains("_countdownScale = style.ClockScale;", wpf, StringComparison.Ordinal);
        Assert.Contains("_countdownUppercase = style.Uppercase;", wpf, StringComparison.Ordinal);
    }

    [Fact]
    public void The_words_are_drawn_as_in_wpf()
    {
        var wpf = Method(Wpf("Controls", "SlideView.xaml.cs"), "private void RenderCountdown(");

        Assert.Contains(
            $"finished ? {N(CountdownLook.FinishedSize)} : {N(CountdownLook.ClockSize)} * _countdownScale", wpf, StringComparison.Ordinal);
        Assert.Contains($"CanvasWidth - {N(CountdownLook.FinishedSideRoom)}", wpf, StringComparison.Ordinal);
        Assert.Contains("_countdownUppercase ? heading.ToUpper(CultureInfo.CurrentCulture) : heading", wpf, StringComparison.Ordinal);
        // And the Mac gets the same through the shared rule.
        var mac = Method(Mac("Controls", "SlideView.axaml.cs"), "private void RenderCountdown(");
        Assert.Contains("CountdownLook.ClockFontSize(_countdownStyle, finished)", mac, StringComparison.Ordinal);
        Assert.Contains("CanvasWidth - CountdownLook.FinishedSideRoom", mac, StringComparison.Ordinal);
    }

    [Fact]
    public void The_window_of_wpf_offers_the_ready_styles_of_core_and_the_same_small_picture()
    {
        var wpf = Wpf("Views", "CountdownWindow.xaml.cs");

        Assert.Contains("foreach (var preset in CountdownStyle.Presets)", wpf, StringComparison.Ordinal);
        Assert.Contains("preset.Uppercase ? \"EMPEZAMOS EN\" : \"Empezamos en\"", wpf, StringComparison.Ordinal);
        Assert.Contains("FontSize = 26 * preset.ClockScale", wpf, StringComparison.Ordinal);
        Assert.Contains("preset.ClockBold ? FontWeights.SemiBold : FontWeights.Light", wpf, StringComparison.Ordinal);
        Assert.Contains("Width = 120", wpf, StringComparison.Ordinal);
        Assert.Contains("Height = 62", wpf, StringComparison.Ordinal);
        Assert.Contains("Color.FromRgb(0x2A, 0x33, 0x48)", wpf, StringComparison.Ordinal);
        Assert.Contains("new CornerRadius(5)", wpf, StringComparison.Ordinal);
        Assert.Contains("new Thickness(8, 2, 8, 3)", wpf, StringComparison.Ordinal);

        var mac = Mac("Views", "CountdownWindow.axaml.cs");
        foreach (var piece in new[]
                 {
                     "_countdown.Presets", "FontSize = 26 * preset.ClockScale", "Width = 120", "Height = 62",
                     "Color.FromRgb(0x2A, 0x33, 0x48)", "new CornerRadius(5)", "new Thickness(8, 2, 8, 3)",
                     "preset.ClockBold ? FontWeight.SemiBold : FontWeight.Light",
                 })
            Assert.Contains(piece, mac, StringComparison.Ordinal);
    }

    [Fact]
    public void The_window_of_wpf_limits_the_style_the_same_way()
    {
        // The window of WPF hands the style normalised, as the Mac's view model does.
        var wpf = Wpf("Views", "CountdownWindow.xaml.cs");

        Assert.Contains(".Normalized()", wpf, StringComparison.Ordinal);
        Assert.Equal(1.4, (CountdownStyle.Classic with { ClockScale = 9 }).Normalized().ClockScale);
        Assert.Equal(0.5, (CountdownStyle.Classic with { ClockScale = 0 }).Normalized().ClockScale);
    }

    [Fact]
    public void The_options_at_zero_and_their_sentences_are_the_ones_of_wpf()
    {
        var code = Wpf("Views", "CountdownWindow.xaml.cs");
        var xaml = Wpf("Views", "CountdownWindow.xaml");

        // The list is built from the same enum, in the same order, with the same names.
        Assert.Contains("Enum.GetValues<CountdownEndAction>().Select(a => new EndChoice(a, CountdownEnd.Name(a)))", code, StringComparison.Ordinal);
        foreach (var sentence in new[]
                 {
                     EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Cero_Nada,
                     EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Cero_Logo,
                     EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Cero_Negro,
                     EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Cero_FaltaElegir,
                 })
            Assert.Contains($"\"{sentence}\"", code, StringComparison.Ordinal);
        Assert.Contains("$\"" + EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Cero_Fondo.Replace("{0}", "{_endMedia.Name}") + "\"", code, StringComparison.Ordinal);
        Assert.Contains("$\"" + EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Cero_PantallaCompleta.Replace("{0}", "{_endMedia.Name}") + "\"", code, StringComparison.Ordinal);

        // The same texts around it, and the same rule for the media of each action.
        Assert.Contains(EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Ademas, xaml, StringComparison.Ordinal);
        Assert.Contains("CountdownEndAction.Video => media.Type == MediaType.Video", code, StringComparison.Ordinal);
        Assert.Contains("_ => media.Type is MediaType.Image or MediaType.Video", code, StringComparison.Ordinal);
        Assert.Contains("items.Take(60)", code, StringComparison.Ordinal);
        Assert.Equal(60, EcclesiaCast.Presentation.ViewModels.LibraryMenus.BackgroundsPerTab);
        Assert.Contains(EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_NadaDeEsteTipo, code, StringComparison.Ordinal);
    }

    [Fact]
    public void The_places_say_what_wpf_says_and_are_saved_the_same_way()
    {
        var xaml = Wpf("Views", "CountdownWindow.xaml");

        foreach (var text in new[]
                 {
                     EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Lugar_Ambos,
                     EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Lugar_Pantalla,
                     EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Lugar_Transmision,
                     EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Lugar_Ayuda,
                 })
            Assert.Contains(text, xaml, StringComparison.Ordinal);

        // The window of WPF hands the place over as the countdown's own switch, which the shared model also does.
        var code = Wpf("Views", "CountdownWindow.xaml.cs");
        Assert.Contains("OnScreen = Place.OnScreen()", code, StringComparison.Ordinal);
        Assert.Contains("EndMedia = _endMedia", code, StringComparison.Ordinal);
    }

    [Fact]
    public void Changing_without_restarting_is_what_wpf_does()
    {
        var xaml = Wpf("Views", "CountdownWindow.xaml");
        var code = Wpf("Views", "CountdownWindow.xaml.cs");
        var keep = Method(code, "private void Keep_Click(");

        // The same button, tip and help, shown only while one runs.
        Assert.Contains($"Content=\"{EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_CambiarSinReiniciar}\"", xaml, StringComparison.Ordinal);
        Assert.Contains($"ToolTip=\"{EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_CambiarSinReiniciarAyuda}\"", xaml, StringComparison.Ordinal);
        Assert.Contains($"Text=\"{EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_AbajoAyuda}\"", xaml, StringComparison.Ordinal);
        Assert.Contains("KeepButton.Visibility = StopButton.Visibility;", code, StringComparison.Ordinal);
        // Only the words travel, pinned to now: the one that runs keeps its time. The time boxes are not read.
        Assert.Contains("new Countdown(DateTimeOffset.Now, heading, finished)", keep, StringComparison.Ordinal);
        Assert.Contains("KeepTime = true;", keep, StringComparison.Ordinal);
        Assert.DoesNotContain("MinutesBox", keep, StringComparison.Ordinal);
        Assert.DoesNotContain("ClockBox", keep, StringComparison.Ordinal);
    }

    [Fact]
    public void The_background_says_what_wpf_says_and_keeps_the_same_rules()
    {
        var xaml = Wpf("Views", "CountdownWindow.xaml");
        var code = Wpf("Views", "CountdownWindow.xaml.cs");

        foreach (var text in new[]
                 {
                     EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Fondo_Puesto,
                     EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Fondo_Logo,
                     EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Fondo_Biblioteca,
                     EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Fondo_EnLaTransmision,
                     EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Fondo_EnLaTransmisionAyuda,
                 })
            Assert.Contains(text, xaml, StringComparison.Ordinal);

        Assert.Contains($"\"{EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Fondo_NotaLogo}\"", code, StringComparison.Ordinal);
        Assert.Contains($"\"{EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Fondo_NotaPuesto}\"", code, StringComparison.Ordinal);
        Assert.Contains("$\"" + EcclesiaCast.Presentation.Strings.Textos.Cuenta_Ventana_Fondo_DeLaBiblioteca.Replace("{0}", "{_backdropMedia.Name}") + "\"", code, StringComparison.Ordinal);
        // One that is gone goes back to the screen; the box of the stream follows the place.
        Assert.Contains("CountdownBackdrop.Library when _backdropMedia is not null => BackdropLibrary", code, StringComparison.Ordinal);
        Assert.Contains("StreamBackdropBox.IsEnabled = Place != CountdownPlace.Screen", code, StringComparison.Ordinal);
        // The same size of the picture of the preview's corner.
        Assert.Contains("Margin=\"8,0,0,6\"", xaml, StringComparison.Ordinal);
    }

    private static string N(double value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>The text from one mark to the next, so a number of another place cannot pass for it.</summary>
    private static string Between(string code, string from, string to)
    {
        var start = code.IndexOf(from, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Ya no está «{from}».");
        var end = code.IndexOf(to, start, StringComparison.Ordinal);
        Assert.True(end > start, $"Ya no está «{to}».");
        return code[start..end];
    }

    /// <summary>The body of one method, so a number of another one cannot pass for it.</summary>
    private static string Method(string code, string signature)
    {
        var start = code.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Ya no está «{signature}».");
        var next = code.IndexOf("\n    private ", start + signature.Length, StringComparison.Ordinal);
        return next < 0 ? code[start..] : code[start..next];
    }

    private static string Wpf(params string[] path) =>
        File.ReadAllText(Path.Combine([Root, "src", "EcclesiaCast.App", .. path]));

    private static string Mac(params string[] path) =>
        File.ReadAllText(Path.Combine([Root, "src", "EcclesiaCast.Desktop", .. path]));

    private static string Root
    {
        get
        {
            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "EcclesiaCast.slnx")))
                folder = folder.Parent;
            return folder!.FullName;
        }
    }
}
