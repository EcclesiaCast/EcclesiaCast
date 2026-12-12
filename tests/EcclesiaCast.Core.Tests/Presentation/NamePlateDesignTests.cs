using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Tests.Presentation;

public class NamePlateDesignTests
{
    [Fact]
    public void Every_ready_design_comes_once_and_survives_being_saved()
    {
        var designs = NamePlateStyle.Designs.ToList();
        Assert.Equal(Enum.GetValues<NamePlateDesign>().Length - 1, designs.Count);
        Assert.Equal(designs.Count, designs.Select(d => d.Design).Distinct().Count());

        var back = NamePlateStyleList.Parse(NamePlateStyleList.ToSetting(designs));
        Assert.Equal(designs.Select(d => d.Clamped()), back);
    }

    [Fact]
    public void A_style_saved_before_the_designs_is_still_the_classic_card()
    {
        var style = Assert.Single(NamePlateStyleList.Parse("""[{"Name":"Prédica"}]"""));

        Assert.Equal(NamePlateDesign.Classic, style.Design);
        Assert.Equal(100, style.Scale);
    }

    [Fact]
    public void The_small_line_and_the_link_are_kept_with_the_plate()
    {
        var plate = NamePlate.Clean("Ana", "", null, false, "Redes con QR", false, " Seguinos ", " https://example.org ")!;

        var back = Assert.Single(NamePlateList.Parse(NamePlateList.ToSetting([plate])));

        Assert.Equal("Seguinos", back.Tag);
        Assert.Equal("https://example.org", back.Link);
    }
}
