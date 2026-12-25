using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Stage;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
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
        public DisplayInfo[] All { get; set; } = all;

        public IReadOnlyList<DisplayInfo> GetDisplays() => All;
    }

    private sealed class Operator(DisplayInfo on, bool guards) : IOperatorScreen
    {
        public DisplayInfo On { get; set; } = on;

        public bool Holds(DisplayInfo display) => display.X == On.X && display.Y == On.Y;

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
    public void A_number_given_to_the_operators_screen_while_open_is_not_followed()
    {
        using var world = new ViewModelWorld();
        var screens = new Screens(Laptop, Projector);
        var vm = world.Build(displayProvider: screens, operatorScreen: new Operator(Laptop, guards: true));
        Assert.Equal(Projector, vm.SelectedDisplay?.Info);

        // The projector's cable is pulled and Windows calls the laptop \\.\DISPLAY2.
        screens.All = [Laptop with { DeviceName = Projector.DeviceName }];
        vm.RefreshDisplaysCommand.Execute(null);

        Assert.True(vm.SelectedDisplay is null or { Floating: true });
    }

    [Fact]
    public void The_chosen_monitor_is_followed_to_its_new_number_the_next_time()
    {
        using var world = new ViewModelWorld();
        var vm = Build(world, null, null, Laptop, screens: [Laptop, Projector, Tv]);
        vm.SelectedDisplay = vm.Displays.Single(d => d.Info == Tv);
        vm.SelectedDisplay = vm.Displays.Single(d => d.Info == Projector);
        Assert.Equal(@"\\.\DISPLAY2", world.Settings.Get("output.choice"));

        var laptop = Laptop with { DeviceName = @"\\.\DISPLAY2" };
        var projector = Projector with { DeviceName = @"\\.\DISPLAY1" };
        vm = Build(world, null, null, laptop, screens: [laptop, projector]);

        Assert.Equal(projector, vm.SelectedDisplay?.Info);
    }

    [Fact]
    public void Once_the_operators_window_is_in_place_what_was_guessed_leaves_its_screen()
    {
        using var world = new ViewModelWorld();
        // At start the operator is taken to be on the main screen; the window comes back on the second.
        var where = new Operator(Laptop, guards: true);
        var vm = world.Build(displayProvider: new Screens(Laptop, Projector), operatorScreen: where);
        Assert.Equal(Projector, vm.SelectedDisplay?.Info);

        where.On = Projector;
        vm.OperatorPlaced();

        Assert.Equal(Laptop, vm.SelectedDisplay?.Info);
        Assert.NotEqual(Laptop, vm.SelectedStageDisplay?.Info);
        // It was the program's choice: nothing is written for the next time.
        Assert.Null(world.Settings.Get("output.choice"));
    }

    [Fact]
    public void What_the_operator_chose_is_left_alone_when_the_window_is_in_place()
    {
        using var world = new ViewModelWorld();
        var where = new Operator(Laptop, guards: true);
        var vm = world.Build(displayProvider: new Screens(Laptop, Projector, Tv), operatorScreen: where);
        vm.SelectedDisplay = vm.Displays.Single(d => d.Info == Tv);

        where.On = Tv;
        vm.OperatorPlaced();

        Assert.Equal(Tv, vm.SelectedDisplay?.Info);
    }

    [Fact]
    public void Wpf_writes_and_follows_the_name_alone()
    {
        using var world = new ViewModelWorld();
        var screens = new Screens(Laptop, Projector, Tv);
        var vm = world.Build(displayProvider: screens, operatorScreen: new Operator(Laptop, guards: false));
        vm.SelectedDisplay = vm.Displays.Single(d => d.Info == Tv);
        vm.OperatorPlaced();
        Assert.Null(world.Settings.Get("output.monitor"));

        var renamed = Laptop with { DeviceName = Tv.DeviceName };
        screens.All = [renamed, Projector];
        vm.RefreshDisplaysCommand.Execute(null);

        Assert.Equal(renamed, vm.SelectedDisplay?.Info);
    }

    [Fact]
    public void Wpf_chooses_as_it_always_did()
    {
        using var world = new ViewModelWorld();

        var vm = Build(world, @"\\.\DISPLAY3", null, Projector, guards: false, screens: [Laptop, Projector]);

        Assert.Equal(Projector, vm.SelectedDisplay?.Info);
    }

    /// <summary>
    /// The test pattern turned the output on. What the operator does on it
    /// meanwhile keeps it on when the pattern goes; moving it to another
    /// screen does not make it theirs. The same in both interfaces.
    /// </summary>
    [Theory]
    [InlineData("nothing", false)]
    [InlineData("logo", true)]
    [InlineData("play", true)]
    [InlineData("F4", true)]
    [InlineData("countdown", true)]
    [InlineData("countdown on the stream", false)]
    [InlineData("off and on", true)]
    [InlineData("another screen", false)]
    public void The_pattern_only_turns_off_the_output_nobody_took(string meanwhile, bool staysOn)
    {
        foreach (var guards in new[] { true, false })
        {
            using var world = new ViewModelWorld();
            world.Settings.Set("output.choice", Projector.DeviceName);
            world.Settings.Set("output.display", Projector.DeviceName);
            var vm = world.Build(displayProvider: new Screens(Laptop, Projector, Tv), operatorScreen: new Operator(Laptop, guards),
                countdownDialog: new Countdowns(meanwhile == "countdown"));
            Assert.False(vm.IsProjecting);
            try
            {
                vm.IsTestPatternShown = true;
                Assert.True(vm.IsProjecting);
                switch (meanwhile)
                {
                    case "logo": vm.ToggleLogoCommand.Execute(null); break;
                    case "play": vm.TogglePlayPauseCommand.Execute(null); break;
                    case "F4": vm.ClearBackgroundCommand.Execute(null); break;
                    case "countdown" or "countdown on the stream": vm.OpenCountdownCommand.Execute(null); break;
                    case "off and on": vm.ToggleOutputCommand.Execute(null); vm.ToggleOutputCommand.Execute(null); break;
                    case "another screen": vm.SelectedDisplay = vm.Displays.Single(d => d.Info == Tv); break;
                }
            }
            finally
            {
                vm.IsTestPatternShown = false;
            }

            Assert.Equal(staysOn, vm.IsProjecting);
        }
    }

    /// <summary>
    /// What was on before the pattern came up and goes on by itself (an image
    /// whose seconds are up, a countdown that ends) does not keep the output
    /// on; the operator who takes it up again does.
    /// </summary>
    [Theory]
    [InlineData("image ends", false)]
    [InlineData("image goes to the next", false)]
    [InlineData("image paused or played", true)]
    [InlineData("countdown goes on", true)]
    public void What_goes_on_by_itself_does_not_take_the_output_from_the_pattern(string meanwhile, bool staysOn)
    {
        using var world = new ViewModelWorld();
        world.Settings.Set("output.choice", Projector.DeviceName);
        world.Settings.Set("output.display", Projector.DeviceName);
        var next = world.Media.Add(new MediaItem { Name = "Dos", Path = "dos.png", Type = MediaType.Image });
        var image = world.Media.Add(new MediaItem
        {
            Name = "Uno", Path = "uno.png", Type = MediaType.Image, ShowSeconds = 1, NextMediaId = next.Id,
            EndBehavior = meanwhile == "image goes to the next" ? VideoEndBehavior.NextMedia : VideoEndBehavior.Stop,
        });
        var vm = world.Build(displayProvider: new Screens(Laptop, Projector, Tv), operatorScreen: new Operator(Laptop, guards: true),
            countdownDialog: new Countdowns(onScreen: true));
        if (meanwhile == "countdown goes on")
        {
            vm.OpenCountdownCommand.Execute(null);
            vm.ToggleCountdownPauseCommand.Execute(null);
        }
        else
        {
            vm.ApplyBackgroundCommand.Execute(image);
            vm.HideOutputCommand.Execute(null);
        }

        Assert.False(vm.IsProjecting);
        try
        {
            vm.IsTestPatternShown = true;
            if (meanwhile == "countdown goes on")
                vm.ToggleCountdownPauseCommand.Execute(null);
            else if (meanwhile == "image paused or played")
                vm.TogglePlayPauseCommand.Execute(null);
            else
            {
                Thread.Sleep(1100);
                world.Timers.Created.Where(t => t.IsEnabled).ToList().ForEach(t => t.RaiseTick());
                Assert.Contains(meanwhile == "image goes to the next" ? "Dos" : "quitado", vm.StatusText);
            }
        }
        finally
        {
            vm.IsTestPatternShown = false;
        }

        Assert.Equal(staysOn, vm.IsProjecting);
    }

    /// <summary>The same with the stage, which the pattern opened.</summary>
    [Theory]
    [InlineData("nothing", false)]
    [InlineData("another screen", false)]
    [InlineData("off and on", true)]
    [InlineData("notes", true)]
    public void The_pattern_only_closes_the_stage_nobody_took(string meanwhile, bool staysOn)
    {
        using var world = new ViewModelWorld();
        var fourth = Tv with { DeviceName = @"\\.\DISPLAY4", X = 5760 };
        world.Settings.Set("output.choice", Projector.DeviceName);
        world.Settings.Set("stage.display", Tv.DeviceName);
        var stage = new Stage();
        var vm = world.Build(displayProvider: new Screens(Laptop, Projector, Tv, fourth),
            operatorScreen: new Operator(Laptop, guards: true), stage: stage);
        vm.OutputAreaTarget = 1;
        try
        {
            vm.IsTestPatternShown = true;
            Assert.Equal(Tv, stage.On);
            if (meanwhile == "another screen")
            {
                vm.SelectedStageDisplay = vm.StageDisplays.Single(d => d.Info == fourth);
                Assert.Equal(fourth, stage.On);
            }
            else if (meanwhile == "notes")
            {
                vm.StageNotesText = "Tres puntos";
                vm.ShowStageNotesCommand.Execute(null);
            }
            else if (meanwhile == "off and on")
            {
                vm.ToggleStageCommand.Execute(null);
                Assert.Null(stage.On);
                vm.ToggleStageCommand.Execute(null);
            }
        }
        finally
        {
            vm.IsTestPatternShown = false;
        }

        Assert.Equal(staysOn, stage.IsVisible);
    }

    private sealed class Stage : IStageWindowService
    {
        public DisplayInfo? On { get; private set; }

        public bool IsVisible => On is not null;

        public event EventHandler? VisibilityChanged;

        public void ShowOn(DisplayInfo display, StageLayout layout) => Put(display);

        public void Hide() => Put(null);

        public void ApplyLayout(StageLayout layout) { }

        public void ResetTimer() { }

        private void Put(DisplayInfo? display)
        {
            On = display;
            VisibilityChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class Countdowns(bool onScreen) : ICountdownDialog
    {
        public CountdownChoice Show(CountdownSettings settings, bool isRunning,
            IReadOnlyList<(string Tab, bool TabOnTop, IReadOnlyList<(MediaItem Media, bool OnTop)> Items)> backgrounds)
        {
            var window = new CountdownViewModel(settings with { Place = onScreen ? CountdownPlace.Screen : CountdownPlace.Stream },
                isRunning, () => DateTimeOffset.Now);
            window.Start();
            return window.Choice!;
        }
    }
}
