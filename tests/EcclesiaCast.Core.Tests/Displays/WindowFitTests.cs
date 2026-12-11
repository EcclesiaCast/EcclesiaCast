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

public class WindowStartTests
{
    private static readonly WindowArea Work = new(0, 0, 1920, 1040);
    private static readonly WindowArea[] OneScreen = [Work];

    private static WindowStart Start(string? saved, params WindowArea[] screens) =>
        WindowStart.For(saved, 1280, 800, 1000, 640, Work, screens.Length == 0 ? OneScreen : screens);

    [Fact]
    public void The_first_time_it_opens_maximized()
    {
        var start = Start(null);
        Assert.True(start.Fit.Maximize);
        Assert.Equal((1280.0, 800.0), (start.Fit.Width, start.Fit.Height));
        Assert.Null(start.Left);
    }

    [Fact]
    public void Left_maximized_it_opens_maximized_with_the_size_it_had_before() =>
        Assert.Equal(new WindowFit(1500, 900, 1000, 640, true), Start("1500;900;max;10;20").Fit);

    [Fact]
    public void Left_not_maximized_it_opens_where_and_how_big_it_was()
    {
        var start = Start("1100;700;normal;200;150");
        Assert.Equal(new WindowFit(1100, 700, 1000, 640, false), start.Fit);
        Assert.Equal((200.0, 150.0), (start.Left, start.Top));
    }

    [Fact]
    public void A_copy_saved_before_161_without_place_opens_centered_at_its_size()
    {
        var start = Start("1100;700;normal");
        Assert.False(start.Fit.Maximize);
        Assert.Null(start.Left);
    }

    [Fact]
    public void On_a_monitor_that_is_no_longer_there_it_opens_centered()
    {
        var start = Start("1100;700;normal;2100;100");
        Assert.False(start.Fit.Maximize);
        Assert.Null(start.Left);
    }

    [Fact]
    public void On_a_second_monitor_to_the_left_it_keeps_its_place()
    {
        var start = Start("1100;700;normal;-1800;100", Work, new WindowArea(-1920, 0, 1920, 1040));
        Assert.Equal((-1800.0, 100.0), (start.Left, start.Top));
    }

    [Fact]
    public void Half_outside_the_screen_it_opens_centered() =>
        Assert.Null(Start("1100;700;normal;1000;100").Left);

    [Fact]
    public void Too_big_for_this_screen_it_opens_maximized() =>
        Assert.True(WindowStart.For("1280;800;normal;0;0", 1280, 800, 1000, 640,
            new WindowArea(0, 0, 1366, 728), [new WindowArea(0, 0, 1366, 728)]).Fit.Maximize);

    [Theory]
    [InlineData("")]
    [InlineData("basura")]
    [InlineData("0;0;normal;0;0")]
    public void Anything_unreadable_opens_maximized(string saved) =>
        Assert.True(Start(saved).Fit.Maximize);

    [Fact]
    public void What_is_saved_reads_back()
    {
        var start = Start(WindowStart.Format(1100.4, 700, false, -5, 30));
        Assert.Equal((1100.0, 700.0, -5.0, 30.0), (start.Fit.Width, start.Fit.Height, start.Left!.Value, start.Top!.Value));
    }
}

public class WindowStartEdgeTests
{
    [Fact]
    public void Snapped_to_the_edge_its_invisible_border_does_not_send_it_to_the_center()
    {
        var work = new WindowArea(0, 0, 1920, 1040);
        var start = WindowStart.For("1100;700;normal;-7;0", 1280, 800, 1000, 640, work, [work]);
        Assert.Equal(-7.0, start.Left);
    }
}
