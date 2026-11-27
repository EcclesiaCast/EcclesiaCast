using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

public sealed class FramingGesturesTests
{
    [Fact]
    public void An_arrow_moves_a_tenth_of_a_point_and_one_point_with_shift()
    {
        Assert.Equal(0.1, FramingGestures.ArrowStep(big: false));
        Assert.Equal(1.0, FramingGestures.ArrowStep(big: true));
    }

    [Fact]
    public void A_drag_is_a_fraction_of_the_screen_as_drawn()
    {
        Assert.Equal(15, FramingGestures.Dragged(5, 40, 400));
        Assert.Equal(-20, FramingGestures.Dragged(5, -100, 400));
    }

    [Fact]
    public void The_screen_inside_a_frame_is_as_wide_as_both_sides_allow()
    {
        Assert.Equal(320, FramingGestures.ScreenWidthIn(320, 400));
        Assert.Equal(320, FramingGestures.ScreenWidthIn(900, 180));
    }

    [Fact]
    public void Reframing_goes_back_to_the_whole_screen_and_keeps_the_rest()
    {
        var form = new MediaForm(
            null, 1, "Campo", "Fondos", 0, 1, 0, 0, 0, null, false, 80, 10,
            220, 12.5, -3, true, 800, 600, 1, 2, "#112233", 4);

        Assert.Equal(
            form with { ZoomPercent = 100, OffsetXPercent = 0, OffsetYPercent = 0, FixedSize = false },
            form.Reframed());
    }

    [Fact]
    public void The_fills_keep_the_special_ones_first_and_the_library_by_tab_and_name()
    {
        MediaItem[] options =
        [
            new() { Id = 0, Name = "(sólo el color)" },
            new() { Id = -1, Name = "(la misma imagen, desenfocada)" },
            new() { Id = 1, Name = "Zeta", Category = "Anuncios" },
            new() { Id = 2, Name = "alfa", Category = "Fondos" },
            new() { Id = 3, Name = "Beta", Category = "anuncios" },
            new() { Id = 4, Name = "Suelto", Category = "" },
        ];

        var ordered = FillOptionGroups.Order(options);

        Assert.Equal([0, -1, 3, 1, 2, 4], ordered.Select(m => m.Id));
        Assert.Equal("Sin imagen de la biblioteca", FillOptionGroups.GroupOf(ordered[1]));
        Assert.Equal("Pestaña «Fondos»", FillOptionGroups.GroupOf(ordered[4]));
        Assert.Equal("Pestaña «Sin pestaña»", FillOptionGroups.GroupOf(ordered[5]));
    }
}
