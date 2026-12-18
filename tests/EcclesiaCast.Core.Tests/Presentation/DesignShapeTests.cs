using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Tests.Presentation;

public class DesignShapeTests
{
    [Theory]
    [InlineData(16d / 9, "16:9")]
    [InlineData(1152d / 768, "3:2")]
    [InlineData(1920d / 1200, "16:10")]
    [InlineData(1080d / 1920, "9:16")]
    [InlineData(2.5, "2,5:1")]
    [InlineData(0.4, "1:2,5")]
    public void Shape_has_the_name_people_use(double ratio, string name) =>
        Assert.Equal(name, SlideCanvas.ForRatio(ratio).ShapeName);
}
