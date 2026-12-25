using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Controls;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The codes the program projects, read back from the picture with
/// <see cref="QrReader"/>, on the shapes of screen the churches use and over
/// the designs that come with the program (review of batch 28y).
/// </summary>
public sealed class QrOnScreenTests
{
    private const string Short = "https://ecclesiacast.org/ofrendas?pago=semanal";

    private static readonly string Long = "https://ejemplo.org/" + new string('a', 580);

    /// <summary>A screen of that shape, with the short side of a cheap LED (768) and not of a full HD.</summary>
    private static QrReading ReadOn(double ratio, SlideView view)
    {
        view.AnimateTransitions = false;
        view.CanvasSource = new OutputCanvas(SlideCanvas.ForRatio(ratio));
        view.State = OutputState.Content;
        var window = new Window
        {
            Width = ratio >= 1 ? Math.Round(768 * ratio) : 768,
            Height = ratio >= 1 ? 768 : Math.Round(768 / ratio),
            Content = view,
        };
        window.Show();
        ScreenBenchTests.Settle();
        using var frame = window.CaptureRenderedFrame()!;
        window.Close();
        return QrReader.Read(frame);
    }

    private static SlideContent Announcement(SermonDesign design, string link)
    {
        var theme = design.ApplyTo(new SlideTheme { Name = "Principal", TextColor = "#FFFFFF", FontFamily = "Segoe UI" });
        var section = SermonSlides.QrAnnouncement("Tiempo de ofrendas", "Gracias por sembrar", link, theme.TextColor, design);
        return SlideContent.FromMarked(section.Text, null, null, theme, section.GetOverride());
    }

    public static TheoryData<double, string> Shapes() => new()
    {
        { 16.0 / 9, Short }, { 3.0 / 2, Short }, { 9.0 / 16, Short },
        { 16.0 / 9, "https://ejemplo.org/campaña/oración-de-los-niños" },
        { 3.0 / 2, "Transferencia: alias IGLESIA.CAMPAÑA — «gracias»" },
        { 16.0 / 9, Long }, { 3.0 / 2, Long },
    };

    [AvaloniaTheory]
    [MemberData(nameof(Shapes))]
    public void The_code_of_an_announcement_reads_over_every_design_made_for_it(double ratio, string link)
    {
        foreach (var design in SermonDesigns.ForQr)
        {
            var read = ReadOn(ratio, new SlideView { Slide = Announcement(design, link) });

            Assert.Equal(link, read.Text);
            Assert.True(read.Margin >= 4 - 2 / read.Module, $"{design.Name}: el margen blanco es de {read.Margin} módulos");
            Assert.True(read.Contrast >= 7, $"{design.Name}: el contraste es de {read.Contrast:0.0}");
            Assert.True(read.Module >= (link == Long ? 2 : 5), $"{design.Name}: cada módulo mide {read.Module:0.0} px");
        }
    }

    [AvaloniaTheory]
    [InlineData(16.0 / 9, 100)]
    [InlineData(16.0 / 9, 50)]
    [InlineData(16.0 / 9, 160)]
    [InlineData(3.0 / 2, 100)]
    [InlineData(3.0 / 2, 160)]
    [InlineData(9.0 / 16, 100)]
    public void The_code_of_a_plate_reads_at_every_size(double ratio, int size)
    {
        var style = NamePlateStyle.Presets.First(s => s.Design == NamePlateDesign.Social);
        var plate = new NamePlate("Iglesia Vida", "@iglesiavida", StyleName: style.Name) { Link = Short, Size = size, Style = style };

        var read = ReadOn(ratio, new SlideView { NamePlate = plate });

        Assert.Equal(Short, read.Text);
        Assert.True(read.Margin >= 4 - 2 / read.Module, $"El margen blanco es de {read.Margin} módulos");
        // At half its size a module takes less than two pixels, and its edges are grey.
        Assert.True(read.Contrast >= (read.Module < 2 ? 4 : 7), $"El contraste es de {read.Contrast:0.0}");
    }
}
