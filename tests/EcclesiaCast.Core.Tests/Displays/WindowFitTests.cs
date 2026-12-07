using EcclesiaCast.Core.Displays;

namespace EcclesiaCast.Core.Tests.Displays;

public class WindowFitTests
{
    [Fact]
    public void A_window_that_fits_opens_as_it_is() =>
        Assert.Equal(new WindowFit(1280, 800, 1000, 640, false), WindowFit.For(1280, 800, 1000, 640, 1920, 1040));

    [Fact]
    public void On_1366x768_it_opens_maximized() =>
        Assert.Equal(new WindowFit(1280, 728, 1000, 640, true), WindowFit.For(1280, 800, 1000, 640, 1366, 728));

    [Fact]
    public void With_Windows_at_125_the_smallest_size_gives_way() =>
        Assert.Equal(new WindowFit(1092.8, 576, 1000, 576, true), WindowFit.For(1280, 800, 1000, 640, 1092.8, 576));
}
