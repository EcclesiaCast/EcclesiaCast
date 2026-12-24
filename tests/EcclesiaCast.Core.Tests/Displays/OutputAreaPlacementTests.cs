using EcclesiaCast.Core.Displays;

namespace EcclesiaCast.Core.Tests.Displays;

/// <summary>
/// Punto 14 de la 1.7.0-prueba.1: el punto de partida de la LED se elige de
/// una lista y «Desde la izquierda» y «Desde arriba» se calculan solos.
/// </summary>
public class OutputAreaPlacementTests
{
    private static readonly OutputArea Led = new(0, 0, 1152, 768);

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1, 384, 0)]
    [InlineData(2, 768, 0)]
    [InlineData(3, 0, 156)]
    [InlineData(4, 384, 156)]
    [InlineData(5, 768, 156)]
    [InlineData(6, 0, 312)]
    [InlineData(7, 384, 312)]
    [InlineData(8, 768, 312)]
    public void Cada_lugar_de_la_lista_da_sus_numeros(int anchor, int x, int y)
    {
        var placed = OutputAreaPlacement.Place(Led, anchor, 1920, 1080);

        Assert.Equal(new OutputArea(x, y, 1152, 768), placed);
        Assert.Equal(anchor, OutputAreaPlacement.AnchorOf(placed, 1920, 1080));
    }

    [Fact]
    public void Numeros_escritos_a_mano_no_son_ningun_lugar()
    {
        Assert.Null(OutputAreaPlacement.AnchorOf(new OutputArea(10, 20, 1152, 768), 1920, 1080));
    }

    [Fact]
    public void Un_area_que_no_entra_se_achica_antes_de_ubicarse()
    {
        var placed = OutputAreaPlacement.Place(new OutputArea(0, 0, 2048, 768), 4, 1920, 1080);

        Assert.Equal(new OutputArea(0, 156, 1920, 768), placed);
    }

    [Fact]
    public void Un_area_del_ancho_de_la_salida_cuenta_como_a_la_izquierda()
    {
        Assert.Equal(3, OutputAreaPlacement.AnchorOf(new OutputArea(0, 156, 1920, 768), 1920, 1080));
    }

    [Fact]
    public void Una_led_vertical_en_el_medio()
    {
        var placed = OutputAreaPlacement.Place(new OutputArea(0, 0, 768, 1152), 4, 1920, 1200);

        Assert.Equal(new OutputArea(576, 24, 768, 1152), placed);
    }
}
