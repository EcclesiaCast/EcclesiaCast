using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Tests.Presentation;

/// <summary>A background for each slide of a song (pedido del 20/12/2026, como en Holyrics).</summary>
public class SlideBackgroundRunTests
{
    private static readonly MediaItem Cancion = new() { Id = 1, Name = "Fondo de la canción" };
    private static readonly MediaItem Coro = new() { Id = 2, Name = "Fondo del coro" };
    private static readonly MediaItem Puente = new() { Id = 3, Name = "Fondo del puente" };
    private static readonly MediaItem AMano = new() { Id = 4, Name = "Elegido a mano" };

    [Fact]
    public void El_coro_pone_su_fondo_y_la_estrofa_siguiente_vuelve_al_de_la_cancion()
    {
        var run = new SlideBackgroundRun();

        Assert.False(run.Enter(null, Cancion, Cancion).Change);
        Assert.Equal(SlideBackgroundStep.Put(Coro), run.Enter(Coro, Cancion, Cancion));
        Assert.Equal(SlideBackgroundStep.Put(Cancion), run.Enter(null, Coro, Cancion));
    }

    [Fact]
    public void Sin_fondo_de_la_cancion_vuelve_el_que_estaba_en_pantalla()
    {
        var run = new SlideBackgroundRun();

        run.Enter(Coro, AMano);
        Assert.Equal(SlideBackgroundStep.Put(AMano), run.Enter(null, Coro));
    }

    [Fact]
    public void Sin_nada_antes_se_saca_el_fondo()
    {
        var run = new SlideBackgroundRun();

        run.Enter(Coro, null);
        Assert.Equal(SlideBackgroundStep.Put(null), run.Enter(null, Coro));
    }

    [Fact]
    public void Con_un_color_propio_de_la_cancion_se_saca_el_medio_para_que_se_vea()
    {
        var run = new SlideBackgroundRun();

        run.Enter(Coro, AMano, songHasFill: true);
        Assert.Equal(SlideBackgroundStep.Put(null), run.Enter(null, Coro, songHasFill: true));
    }

    [Fact]
    public void Dos_coros_seguidos_con_el_mismo_fondo_no_lo_vuelven_a_poner()
    {
        var run = new SlideBackgroundRun();

        run.Enter(Coro, Cancion, Cancion);
        Assert.False(run.Enter(Coro, Coro, Cancion).Change);
    }

    [Fact]
    public void De_un_fondo_propio_a_otro_y_despues_vuelve_el_de_antes_del_primero()
    {
        var run = new SlideBackgroundRun();

        run.Enter(Coro, AMano);
        Assert.Equal(SlideBackgroundStep.Put(Puente), run.Enter(Puente, Coro));
        Assert.Equal(SlideBackgroundStep.Put(AMano), run.Enter(null, Puente));
    }

    [Fact]
    public void Un_fondo_cambiado_a_mano_durante_el_coro_se_respeta()
    {
        var run = new SlideBackgroundRun();

        run.Enter(Coro, Cancion, Cancion);
        Assert.False(run.Enter(null, AMano, Cancion).Change);

        // Y después, una estrofa más tampoco lo toca.
        Assert.False(run.Enter(null, AMano, Cancion).Change);
    }

    [Fact]
    public void Al_salir_de_la_cancion_se_devuelve_el_fondo_que_tapaba()
    {
        var run = new SlideBackgroundRun();

        run.Enter(Coro, AMano);
        Assert.Equal(SlideBackgroundStep.Put(AMano), run.Leave(Coro));
        Assert.False(run.Leave(AMano).Change);
    }

    [Fact]
    public void Sin_fondos_propios_nunca_toca_nada()
    {
        var run = new SlideBackgroundRun();

        Assert.False(run.Enter(null, AMano).Change);
        Assert.False(run.Leave(AMano).Change);
        Assert.Null(run.Put);
    }
}
