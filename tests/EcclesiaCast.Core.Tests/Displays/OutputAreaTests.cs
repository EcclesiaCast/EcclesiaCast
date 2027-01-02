using EcclesiaCast.Core.Displays;

namespace EcclesiaCast.Core.Tests.Displays;

public class OutputAreaTests
{
    [Fact]
    public void Se_guarda_y_se_lee_igual()
    {
        var area = new OutputArea(10, 20, 1152, 768);

        Assert.Equal("1152x768+10+20", area.ToSetting());
        Assert.Equal(area, OutputArea.Parse(area.ToSetting()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1152x768")]
    [InlineData("1152x768+0")]
    [InlineData("ancho x alto+0+0")]
    [InlineData("1152x768+-5+0")]
    public void Lo_que_no_es_un_area_no_se_toma(string? text) =>
        Assert.Null(OutputArea.Parse(text));

    [Fact]
    public void El_led_de_la_iglesia_entra_arriba_a_la_izquierda_de_1080p()
    {
        var area = new OutputArea(0, 0, 1152, 768).FitIn(1920, 1080);

        Assert.Equal(new OutputArea(0, 0, 1152, 768), area);
        Assert.False(area.IsWhole(1920, 1080));
    }

    [Fact]
    public void Un_area_corrida_de_mas_vuelve_adentro_de_la_salida()
    {
        var area = new OutputArea(1000, 500, 1152, 768).FitIn(1920, 1080);

        Assert.Equal(new OutputArea(768, 312, 1152, 768), area);
    }

    [Fact]
    public void Un_area_mas_grande_que_la_salida_se_achica_a_la_salida()
    {
        var area = new OutputArea(0, 0, 2560, 1024).FitIn(1920, 1080);

        Assert.Equal(new OutputArea(0, 0, 1920, 1024), area);
    }

    [Fact]
    public void Un_area_minuscula_es_un_error_de_tipeo_y_se_agranda()
    {
        var area = new OutputArea(0, 0, 5, 0).FitIn(1920, 1080);

        Assert.Equal(OutputArea.MinSide, area.Width);
        Assert.Equal(OutputArea.MinSide, area.Height);
    }

    [Fact]
    public void Toda_la_salida_no_cambia_nada()
    {
        Assert.True(new OutputArea(0, 0, 1920, 1080).IsWhole(1920, 1080));
    }

    [Theory]
    [InlineData(1152, 768, "3:2")]
    [InlineData(1920, 1080, "16:9")]
    [InlineData(1024, 768, "4:3")]
    [InlineData(1920, 768, "5:2")]
    [InlineData(1366, 768, "1,78:1")]
    public void La_proporcion_se_dice_corta(int width, int height, string expected) =>
        Assert.Equal(expected, OutputArea.RatioText(width, height));
}
