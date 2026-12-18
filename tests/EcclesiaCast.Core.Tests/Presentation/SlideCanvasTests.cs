using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Tests.Presentation;

public class SlideCanvasTests
{
    [Fact]
    public void Una_pantalla_16_9_queda_en_1920x1080_justo()
    {
        Assert.Equal(SlideCanvas.Design, SlideCanvas.ForRatio(16d / 9d));
        // 1366×768 no es 16:9 exacto, pero da lo mismo a un pixel.
        Assert.Equal(SlideCanvas.Design, SlideCanvas.ForRatio(1366d / 768d));
        Assert.True(SlideCanvas.ForRatio(16d / 9d).IsDesign);
    }

    [Theory]
    [InlineData(1152, 768, 1620, 1080)] // el LED de la iglesia, 3:2
    [InlineData(2500, 1000, 2700, 1080)] // una LED ancha de campamento, 2,5:1
    [InlineData(1024, 768, 1440, 1080)] // 4:3
    [InlineData(1920, 1200, 1728, 1080)] // 16:10
    [InlineData(1080, 1920, 1080, 1920)] // vertical: el lado corto sigue en 1080
    public void El_lado_corto_queda_en_1080_y_el_otro_sigue_a_la_pantalla(
        int screenWidth, int screenHeight, double width, double height)
    {
        var canvas = SlideCanvas.ForRatio((double)screenWidth / screenHeight);

        Assert.Equal(new SlideCanvas(width, height), canvas);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Una_forma_sin_sentido_es_16_9(double ratio)
    {
        Assert.Equal(SlideCanvas.Design, SlideCanvas.ForRatio(ratio));
    }

    [Fact]
    public void Una_forma_exagerada_se_limita()
    {
        Assert.Equal(SlideCanvas.MaxRatio * 1080, SlideCanvas.ForRatio(50).Width);
        Assert.Equal(1080 / SlideCanvas.MinRatio, SlideCanvas.ForRatio(0.01).Height);
    }

    [Fact]
    public void Una_caja_dibujada_sobre_1920x1080_se_estira_al_lienzo()
    {
        var wide = SlideCanvas.ForRatio(2.5); // 2700×1080

        // Una caja en el tercio de abajo, de lado a lado del medio.
        var (x, y, w, h) = wide.Place(480, 720, 960, 300);

        Assert.Equal(675, x, 6);
        Assert.Equal(720, y, 6);
        Assert.Equal(1350, w, 6);
        Assert.Equal(300, h, 6);
    }

    [Fact]
    public void Un_cuadro_extra_se_estira_y_su_letra_no_cambia()
    {
        var box = SlideTextBox.Fresh() with { FontSize = 60 };
        var placed = SlideCanvas.ForRatio(1.5).Place(box); // 1620×1080

        Assert.Equal(box.X * 1620 / 1920, placed.X, 6);
        Assert.Equal(box.Width * 1620 / 1920, placed.Width, 6);
        Assert.Equal(box.Y, placed.Y, 6);
        Assert.Equal(60, placed.FontSize);
        Assert.Same(box, SlideCanvas.Design.Place(box));
    }
}
