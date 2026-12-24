using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Core.Tests.Songs;

/// <summary>Where a slide keeps its own background (pedido del 20/12/2026): in its design.</summary>
public class SlideOwnBackgroundTests
{
    [Fact]
    public void Se_guarda_y_se_lee_con_la_diapositiva()
    {
        var section = new SongSection { Label = "Coro", Text = "Santo" };

        section.SetOverride(SlideOverride.WithBackground(section.GetOverride(), 7));

        Assert.Equal(7, section.GetOverride()!.BackgroundMediaId);
    }

    [Fact]
    public void Quitarlo_deja_el_diseno_y_sin_diseno_no_queda_nada()
    {
        var designed = SlideOverride.WithBackground(new SlideOverride(FontSize: 90), 7)!;
        Assert.Equal(90, SlideOverride.WithBackground(designed, null)!.FontSize);

        Assert.Null(SlideOverride.WithBackground(new SlideOverride(BackgroundMediaId: 7), null));
    }

    [Fact]
    public void Solo_el_fondo_no_cuenta_como_diapositiva_disenada()
    {
        Assert.False(new SlideOverride(BackgroundMediaId: 7).HasDesign);
        Assert.True(new SlideOverride(FontSize: 90, BackgroundMediaId: 7).HasDesign);
    }

    [Fact]
    public void Pegar_un_formato_no_cambia_el_fondo_de_la_diapositiva()
    {
        var source = new SlideOverride(FontSize: 120, BackgroundMediaId: 1);
        var target = new SlideOverride(BackgroundMediaId: 2);

        var pasted = SlideFormats.CopyFormat(source, target)!;

        Assert.Equal(120, pasted.FontSize);
        Assert.Equal(2, pasted.BackgroundMediaId);
        Assert.Null(SlideFormats.CopyFormat(source, null)!.BackgroundMediaId);
    }

    [Fact]
    public void Volver_al_diseno_guardado_conserva_el_fondo_de_ahora()
    {
        var original = new SlideOverride(FontSize: 80);
        var now = new SlideOverride(FontSize: 100, BackgroundMediaId: 3);

        var back = SermonSlides.TakeLookFrom(now, original)!;

        Assert.Equal(80, back.FontSize);
        Assert.Equal(3, back.BackgroundMediaId);
    }

    [Fact]
    public void Viaja_en_el_historial_de_cambios()
    {
        var song = new Song { Title = "Santo", Sections = [new SongSection { Label = "Coro", Text = "Santo" }] };
        song.Sections[0].SetOverride(new SlideOverride(BackgroundMediaId: 9));

        var restored = new Song { Title = "Santo" };
        SongSnapshot.Of(song).ApplyTo(restored);

        Assert.Equal(9, restored.Sections.Single().GetOverride()!.BackgroundMediaId);
    }
}
