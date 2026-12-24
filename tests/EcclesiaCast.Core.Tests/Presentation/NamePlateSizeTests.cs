using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Tests.Presentation;

public class NamePlateSizeTests
{
    [Fact]
    public void Size_scales_the_style_of_that_plate_only()
    {
        var style = NamePlateStyle.Classic with { Scale = 120 };
        var plate = new NamePlate("Ana") { Style = style, Size = 50 };

        Assert.Equal(60, plate.Look.Scale);
        Assert.Equal(120, style.Scale);
        Assert.Same(style, (plate with { Size = 100 }).Look);
    }

    [Fact]
    public void Size_is_saved_with_the_plate_and_old_lists_read_as_full_size()
    {
        var saved = NamePlateList.ToSetting([new NamePlate("Ana") { Size = 80 }]);

        Assert.Equal(80, NamePlateList.Parse(saved)[0].Size);
        Assert.Equal(100, NamePlateList.Parse("""[{"Name":"Ana"}]""")[0].Size);
        Assert.Equal(NamePlate.MaxSize, NamePlate.Clean("Ana", "", null, false, "", size: 900)!.Size);
    }

    [Fact]
    public void A_picture_leaves_the_plate_without_its_qr_code()
    {
        var plate = new NamePlate("Ana") { Link = "https://example.org" };

        Assert.Equal(plate.Link, plate.QrLink);
        Assert.Equal("", (plate with { ImagePath = "logo.png" }).QrLink);
    }
}
