using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

[Collection("ViewModels")]
public sealed class NamePlateDesignerViewModelTests
{
    private static readonly NamePlate Sample = new("Juan Pérez", "Pastor", StyleName: "moderna");

    private static NamePlateDesignerViewModel New(
        IReadOnlyList<NamePlateStyle>? styles = null, ManualTimers? timers = null, IUiDispatcher? dispatcher = null) =>
        new(Sample, styles ?? NamePlateStyle.Presets, new FixedColorPicker("#00FF00"), new NoFonts(),
            timers ?? new ManualTimers(), dispatcher ?? new InlineDispatcher());

    [Fact]
    public void Opens_on_the_style_of_the_plate_and_shows_it_still()
    {
        var vm = New();

        Assert.Equal("Moderna", vm.Selected.Name);
        Assert.Equal("Moderna", vm.Preview.Plate!.Style!.Name);
        Assert.Equal("Juan Pérez", vm.Preview.Plate.Name);
        Assert.False(vm.Preview.Animate);
    }

    [Fact]
    public void A_style_that_is_not_there_opens_on_the_first()
    {
        var vm = new NamePlateDesignerViewModel(
            Sample with { StyleName = "Otra" }, NamePlateStyle.Presets, new FixedColorPicker(null), new NoFonts(),
            new ManualTimers(), new InlineDispatcher());

        Assert.Equal(0, vm.Index);
    }

    [Fact]
    public void New_and_duplicate_take_a_free_name_and_are_chosen()
    {
        var vm = New();

        vm.Duplicate();
        Assert.StartsWith("Moderna", vm.Selected.Name);
        Assert.NotEqual("Moderna", vm.Selected.Name);
        Assert.Equal(vm.Styles.Count - 1, vm.Index);

        vm.New();
        Assert.Equal("Estilo nuevo", vm.Selected.Name);
        vm.New();
        Assert.NotEqual("Estilo nuevo", vm.Selected.Name);
        Assert.Equal(NamePlateStyle.Classic.BackgroundColor, vm.Selected.BackgroundColor);
    }

    [Fact]
    public void Delete_asks_and_the_last_style_cannot_go()
    {
        using (new ScriptedNotices().No())
            Assert.False(New().Delete());

        using var notices = new ScriptedNotices().Yes();
        var vm = New([NamePlateStyle.Classic, NamePlateStyle.Presets[1]]);
        vm.Select(1);
        Assert.True(vm.CanDelete);
        Assert.True(vm.Delete());
        Assert.Contains("pasan a «" + NamePlateStyle.Classic.Name + "»", notices.Asked[0].Message);
        Assert.Equal(0, vm.Index);
        Assert.False(vm.CanDelete);
        Assert.False(vm.Delete());
        Assert.Single(notices.Asked);
    }

    [Fact]
    public void Restore_brings_back_the_ready_styles_that_are_missing()
    {
        using var notices = new ScriptedNotices().Yes();
        var vm = New([NamePlateStyle.Presets[2] with { Name = "Propio" }]);

        Assert.True(vm.Restore());
        Assert.Equal(1 + NamePlateStyle.Presets.Count, vm.Styles.Count);
        Assert.Equal(1, vm.Index);

        Assert.False(vm.Restore());
        Assert.Equal("Ya están todos los estilos listos.", notices.Asked[^1].Message);
    }

    [Fact]
    public void Apply_keeps_the_fields_inside_their_ranges_and_never_repeats_a_name()
    {
        var vm = New();
        var changed = 0;
        vm.PreviewChanged += (_, _) => changed++;

        Assert.False(vm.Apply(vm.Selected with { NameSize = 5000 }));
        Assert.True(vm.Selected.NameSize < 5000);
        Assert.Equal(1, changed);

        Assert.True(vm.Apply(vm.Selected with { Name = NamePlateStyle.Classic.Name.ToUpperInvariant() }));
        Assert.Equal("Moderna", vm.Selected.Name);

        Assert.True(vm.Apply(vm.Selected with { Name = "Moderna 2" }));
        Assert.Equal("Moderna 2", vm.Design.ChosenStyle);
        Assert.Equal("Moderna 2", vm.Preview.Plate!.Style!.Name);
    }

    [Fact]
    public void Play_in_hides_the_plate_and_brings_it_in_once_the_screen_is_idle()
    {
        var dispatcher = new QueuedDispatcher();
        var vm = New(dispatcher: dispatcher);

        vm.PlayIn();
        Assert.Null(vm.Preview.Plate);

        var (action, priority) = Assert.Single(dispatcher.Queued);
        Assert.Equal(UiPriority.Background, priority);
        action();
        Assert.NotNull(vm.Preview.Plate);
        Assert.True(vm.Preview.Animate);
    }

    [Fact]
    public void Play_out_takes_the_plate_away_and_brings_it_back_still_after_the_exit_and_900_ms()
    {
        var timers = new ManualTimers();
        var vm = New(timers: timers);

        vm.PlayOut();
        Assert.Null(vm.Preview.Plate);
        Assert.True(vm.Preview.Animate);

        var back = timers.Running(TimeSpan.FromMilliseconds(vm.Selected.ExitMs + 900));
        back.RaiseTick();
        Assert.False(back.IsEnabled);
        Assert.NotNull(vm.Preview.Plate);
        Assert.False(vm.Preview.Animate);
    }

    [Fact]
    public void The_boxes_read_and_write_by_their_place()
    {
        foreach (var (animation, i) in NamePlateMedia.Animations.Select((a, i) => (a.Animation, i)))
        {
            Assert.Equal(i, NamePlateDesignerViewModel.EnterIndex(animation));
            Assert.Equal(animation, NamePlateDesignerViewModel.EnterAt(i));
        }

        foreach (var (exit, i) in NamePlateMedia.Exits.Select((a, i) => (a.Exit, i)))
        {
            Assert.Equal(i, NamePlateDesignerViewModel.ExitIndex(exit));
            Assert.Equal(exit, NamePlateDesignerViewModel.ExitAt(i));
        }

        Assert.Equal(NamePlateMedia.Animations[0].Animation, NamePlateDesignerViewModel.EnterAt(-1));
        Assert.Equal(0, NamePlateDesignerViewModel.Option(-1));
        Assert.Equal("#000000", NamePlateDesignerViewModel.Swatch("rojo"));
        Assert.Equal("#FFAA00", NamePlateDesignerViewModel.Swatch("ffaa00"));
    }

    [Fact]
    public void Pick_color_asks_with_what_the_field_holds()
    {
        var picker = new FixedColorPicker("#123456");
        var vm = new NamePlateDesignerViewModel(
            Sample, NamePlateStyle.Presets, picker, new NoFonts(), new ManualTimers(), new InlineDispatcher());

        Assert.Equal("#123456", vm.PickColor("  #FFFFFF "));
        Assert.Equal("#FFFFFF", picker.AskedWith);
    }

    private sealed class QueuedDispatcher : IUiDispatcher
    {
        public List<(Action Action, UiPriority Priority)> Queued { get; } = [];

        public bool CheckAccess() => true;

        public void Post(Action action) => Queued.Add((action, UiPriority.Normal));

        public void Post(Action action, UiPriority priority) => Queued.Add((action, priority));

        public Task InvokeAsync(Action action)
        {
            action();
            return Task.CompletedTask;
        }

        public Task<T> InvokeAsync<T>(Func<T> function) => Task.FromResult(function());
    }
}
