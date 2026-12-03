using EcclesiaCast.Core.Logos;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

public sealed class TopBarMenusTests
{
    [Fact]
    public void Without_logos_the_menu_says_so_and_still_opens_the_manager()
    {
        using var world = new ViewModelWorld();
        var vm = world.Build();
        // An empty library gets «Reunión general» on its own: the operator deleted it.
        vm.Logos.Clear();

        var rows = TopBarMenus.Logos(vm);

        Assert.Equal(["(todavía no hay logos)", "", "Administrar logos…"], rows.Select(r => r.Header));
        Assert.False(rows[0].IsEnabled);
        Assert.Equal(MenuRowKind.Separator, rows[1].Kind);
        Assert.Same(vm.OpenLogosCommand, rows[2].Command);
    }

    [Fact]
    public void Every_logo_is_a_row_and_the_chosen_one_is_ticked()
    {
        using var world = new ViewModelWorld();
        world.Logos.Save(new Logo { Name = "General" });
        world.Logos.Save(new Logo { Name = "Jóvenes" });
        var vm = world.Build();
        vm.SelectedLogo = vm.Logos.Single(l => l.Name == "Jóvenes");

        var rows = TopBarMenus.Logos(vm);

        Assert.Equal(["General", "Jóvenes", "", "Administrar logos…"], rows.Select(r => r.Header));
        Assert.All(rows.Take(2), r => Assert.True(r.Checkable));
        Assert.Equal([false, true], rows.Take(2).Select(r => r.IsChecked));
        Assert.Same(vm.SelectLogoCommand, rows[0].Command);
        Assert.Equal("General", ((Logo)rows[0].CommandParameter!).Name);
    }

    [Fact]
    public void The_stage_menu_has_its_layouts_its_screens_and_the_timer_with_titles()
    {
        using var world = new ViewModelWorld();
        var vm = world.Build();

        var rows = TopBarMenus.Stage(vm);

        Assert.Equal(new MenuRow(MenuRowKind.Title, "Escenario", IsEnabled: false), rows[0]);
        var layouts = rows.Skip(1).TakeWhile(r => r.Checkable).ToList();
        Assert.Equal(vm.StageLayouts.Select(l => l.Name), layouts.Select(r => r.Header));
        Assert.Single(layouts, r => r.IsChecked);
        Assert.Equal(vm.ActiveStageLayout?.Name, layouts.Single(r => r.IsChecked).Header);

        var edit = rows[1 + layouts.Count];
        Assert.Equal("✏️  Editar los escenarios…", edit.Header);
        Assert.Same(vm.EditStageCommand, edit.Command);
        Assert.Equal(MenuRowKind.Separator, rows[2 + layouts.Count].Kind);
        Assert.Equal("Pantalla del escenario", rows[3 + layouts.Count].Header);
        Assert.Equal(MenuRowKind.Title, rows[3 + layouts.Count].Kind);

        var screens = rows.Skip(4 + layouts.Count).TakeWhile(r => r.Kind == MenuRowKind.Item).ToList();
        Assert.Equal(vm.StageDisplays.Select(d => d.Label), screens.Select(r => r.Header));
        Assert.Equal(MenuRowKind.Separator, rows[^2].Kind);
        Assert.Equal("⟲  Poner el cronómetro en cero", rows[^1].Header);
        Assert.Same(vm.ResetStageTimerCommand, rows[^1].Command);

        // Choosing a layout or a screen does what the click did in WPF.
        var other = vm.StageLayouts.First(l => !ReferenceEquals(l, vm.ActiveStageLayout));
        layouts.Single(r => r.Header == other.Name).Click!();
        Assert.Same(other, vm.ActiveStageLayout);
        Assert.True(TopBarMenus.Stage(vm).Single(r => r.Header == other.Name).IsChecked);

        screens[^1].Click!();
        Assert.Equal(vm.StageDisplays[^1].Info.DeviceName, vm.SelectedStageDisplay?.Info.DeviceName);
        Assert.True(TopBarMenus.Stage(vm).Single(r => r.Header == screens[^1].Header).IsChecked);
    }
}
