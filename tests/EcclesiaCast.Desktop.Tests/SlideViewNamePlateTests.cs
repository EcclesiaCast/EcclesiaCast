using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Controls;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The name plate on the Avalonia slide (batch 17b), as SlideView.NamePlate.cs of WPF.</summary>
public sealed class SlideViewNamePlateTests
{
    private static T Named<T>(SlideView view, string name) where T : Control =>
        view.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

    private static SlideView Drawn(NamePlate plate, out SlideDrawing drawing)
    {
        var view = new SlideView { AnimateTransitions = false, Slide = new SlideContent("Cantad alegres al Señor") };
        drawing = new SlideDrawing(view);
        view.NamePlate = plate;
        drawing.Settle();
        return view;
    }

    [AvaloniaFact]
    public void The_plate_shows_the_name_and_the_role_with_its_style()
    {
        var style = NamePlateStyle.Presets.Single(s => s.Name == "Moderna");
        var view = Drawn(new NamePlate("Juan Pérez", "Pastor", StyleName: "Moderna") { Style = style }, out var drawing);
        using var _ = drawing;

        var layer = Named<Grid>(view, "NamePlateLayer");
        Assert.True(layer.IsVisible);
        Assert.Equal("Juan Pérez", Named<TextBlock>(view, "NamePlateName").Text);
        Assert.Equal("Pastor", Named<TextBlock>(view, "NamePlateRole").Text);
        Assert.Equal(style.NameSize, Named<TextBlock>(view, "NamePlateName").FontSize);
        Assert.Equal(new Thickness(style.MarginSide, 0, 0, style.MarginBottom), layer.Margin);
        Assert.Equal(new CornerRadius(style.CornerRadius), Named<Border>(view, "NamePlateCard").CornerRadius);
        Assert.Equal(new Thickness(0, 0, 0, style.AccentThickness), Named<Border>(view, "NamePlateCard").BorderThickness);
        Assert.False(Named<Rectangle>(view, "NamePlateBar").IsVisible);
        Assert.True(layer.Bounds.Width > 100);
    }

    [AvaloniaFact]
    public void The_news_style_puts_the_name_on_a_block_and_the_right_one_goes_right_in_capitals()
    {
        var style = NamePlateStyle.Presets.Single(s => s.Name == "Noticias") with
        {
            Align = NamePlateAlign.Right,
            Uppercase = true,
        };
        var view = Drawn(new NamePlate("Ana", "Diaconisa") { Style = style }, out var drawing);
        using var _ = drawing;

        Assert.Equal("ANA", Named<TextBlock>(view, "NamePlateName").Text);
        Assert.Equal(HorizontalAlignment.Right, Named<Grid>(view, "NamePlateLayer").HorizontalAlignment);
        Assert.Equal(Color.Parse(style.AccentColor),
            ((ISolidColorBrush)Named<Border>(view, "NamePlateNameBox").Background!).Color);
        Assert.Equal(new Thickness(0), Named<Border>(view, "NamePlateCard").Padding);
    }

    [AvaloniaFact]
    public void Without_movement_the_plate_goes_at_once()
    {
        var view = Drawn(new NamePlate("Juan Pérez", "Pastor"), out var drawing);
        using var _ = drawing;

        view.NamePlate = null;
        drawing.Settle();

        Assert.False(Named<Grid>(view, "NamePlateLayer").IsVisible);
    }

    [AvaloniaFact]
    public void The_plate_sits_above_the_notice_at_the_foot()
    {
        var view = Drawn(new NamePlate("Juan Pérez", "Pastor"), out var drawing);
        using var _ = drawing;

        view.Overlay = "Hoy después del culto: almuerzo en el salón";
        drawing.Settle();

        var notice = Named<Border>(view, "OverlayLayer").Bounds.Height;
        Assert.True(notice > 0);
        Assert.Equal(notice + 40, Named<Grid>(view, "NamePlateLayer").Margin.Bottom);
    }
}
