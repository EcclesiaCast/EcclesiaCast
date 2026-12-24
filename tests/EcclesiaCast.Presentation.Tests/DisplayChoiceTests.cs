using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>Which screen the output and the stage start on.</summary>
public sealed class DisplayChoiceTests
{
    private static readonly DisplayInfo Laptop = new(@"\\.\DISPLAY1", 0, 0, 1920, 1080, true, Monitor: "Pantalla integrada");
    private static readonly DisplayInfo Projector = new(@"\\.\DISPLAY2", 1920, 0, 1920, 1080, false, Monitor: "EPSON PJ");
    private static readonly DisplayInfo Tv = new(@"\\.\DISPLAY3", 3840, 0, 1920, 1080, false, Monitor: "Samsung");

    private sealed class Screens(params DisplayInfo[] all) : IDisplayProvider
    {
        public IReadOnlyList<DisplayInfo> GetDisplays() => all;
    }

    private sealed class Operator(DisplayInfo on, bool guards) : IOperatorScreen
    {
        public bool Holds(DisplayInfo display) => display.X == on.X && display.Y == on.Y;

        public bool GuardsTheChoice => guards;
    }

    private static MainViewModel Build(ViewModelWorld world, string? output, string? stage, DisplayInfo operatorOn,
        bool guards = true, IPlatformInfo? platform = null, params DisplayInfo[] screens)
    {
        if (output is not null)
        {
            world.Settings.Set("output.choice", output);
            world.Settings.Set("output.display", output);
        }

        if (stage is not null)
            world.Settings.Set("stage.display", stage);
        return world.Build(platformInfo: platform, displayProvider: new Screens(screens),
            operatorScreen: new Operator(operatorOn, guards));
    }

    [Theory]
    [InlineData(@"\\.\DISPLAY2")] // as WPF keeps it
    [InlineData("EPSON PJ")] // as the first Avalonia builds kept it
    public void The_remembered_screen_is_found_by_either_name(string saved)
    {
        using var world = new ViewModelWorld();

        var vm = Build(world, saved, "Samsung", Laptop, screens: [Laptop, Projector, Tv]);

        Assert.Equal(Projector, vm.SelectedDisplay?.Info);
        Assert.Equal(Tv, vm.SelectedStageDisplay?.Info);
    }

    [Fact]
    public void A_missing_screen_is_never_replaced_by_the_operators()
    {
        using var world = new ViewModelWorld();

        // The operator works on the second screen and the projector is off.
        var vm = Build(world, @"\\.\DISPLAY3", @"\\.\DISPLAY9", Projector, screens: [Laptop, Projector]);

        Assert.Equal(Laptop, vm.SelectedDisplay?.Info);
        Assert.Null(vm.SelectedStageDisplay);
    }

    [Fact]
    public void Two_monitors_of_one_name_are_not_guessed_between()
    {
        using var world = new ViewModelWorld();
        var twin = Tv with { Monitor = "EPSON PJ" };

        var vm = Build(world, "EPSON PJ", null, Projector, screens: [Laptop, Projector, twin]);

        Assert.Equal(twin, vm.SelectedDisplay?.Info);
    }

    [Fact]
    public void With_only_the_operators_screen_left_and_no_window_none_is_chosen()
    {
        using var world = new ViewModelWorld();

        var vm = Build(world, @"\\.\DISPLAY2", null, Laptop,
            platform: new AllFeatures(Feature.FloatingOutput), screens: [Laptop]);

        Assert.Null(vm.SelectedDisplay);
    }

    [Fact]
    public void Wpf_chooses_as_it_always_did()
    {
        using var world = new ViewModelWorld();

        var vm = Build(world, @"\\.\DISPLAY3", null, Projector, guards: false, screens: [Laptop, Projector]);

        Assert.Equal(Projector, vm.SelectedDisplay?.Info);
    }
}
