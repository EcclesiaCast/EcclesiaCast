using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>«Letra para destacar» of one slide in the designer (batch 28z).</summary>
public sealed class SongDesignerEmphasisTests
{
    private static SongDesignerViewModel Designer(string? themes)
    {
        var vm = new SongDesignerViewModel(
            new Song { Title = "Vive", Sections = [new SongSection { Label = "Coro", Text = "Cristo *vive*" }] },
            new SlideTheme { Name = "Azul", FontFamily = "Segoe UI", EmphasisFontFamily = themes },
            new FixedColorPicker("#123456"), new NoFonts());
        vm.SelectSlide(0);
        return vm;
    }

    private static string? Kept(SongDesignerViewModel vm) => vm.OverrideOf(0)!.EmphasisFontFamily;

    private static void Write(SongDesignerViewModel vm, string font)
    {
        var panel = vm.Panel(vm.OverrideOf(0)!, 0);
        vm.ApplyStyle(0, new SongStyleForm(panel.FontFamily, panel.FontSize, panel.Bold, panel.Italic,
            panel.Color, panel.AlignH, panel.AlignV, EmphasisFont: font));
    }

    [Theory]
    [InlineData(null, "Arial", "Arial")]
    [InlineData(null, "  ", null)]
    [InlineData("Georgia", "", null)]
    [InlineData("Georgia", "georgia", null)]
    [InlineData("Georgia", "Arial", "Arial")]
    public void It_is_kept_only_when_it_is_not_the_theme_s(string? themes, string written, string? kept)
    {
        var vm = Designer(themes);
        Write(vm, written);

        Assert.Equal(kept, Kept(vm));
        Assert.Equal(kept ?? themes ?? string.Empty, vm.Panel(vm.OverrideOf(0)!, 0).EmphasisFont);
    }

    [Fact]
    public void What_was_written_differs_only_when_applying_it_would_change_the_slide()
    {
        var vm = Designer("Georgia");

        Assert.False(vm.EmphasisFontDiffers(0, "Georgia"));
        Assert.False(vm.EmphasisFontDiffers(0, ""));
        Assert.True(vm.EmphasisFontDiffers(0, "Arial"));
        Write(vm, "Arial");
        Assert.False(vm.EmphasisFontDiffers(0, "arial"));
        Assert.True(vm.EmphasisFontDiffers(0, ""));
    }
}
