using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>«Sólo en la transmisión» in the «Placas» tab (batch 28m): the plate goes to the stream and not to the projector.</summary>
public sealed partial class MainWindowTests
{
    [AvaloniaFact]
    public void A_plate_marked_for_the_stream_only_stays_off_the_projector_and_off_LIVE()
    {
        using var open = new OpenWindow();
        ChooseTool(open, "TabPlates");
        var live = open.Named<Controls.ProjectedView>("LiveView").SlideView;
        var check = InTool<CheckBox>(open, "PlatesBody", "PlateStreamOnlyCheck");
        open.Vm.NamePlateName = "Ana Ruiz";

        Click(open, check);
        Assert.True(open.Vm.NamePlateStreamOnly);
        Click(open, InTool<Button>(open, "PlatesBody", "PlateShowButton"));

        // It is on the screen of the program (the stream takes it from there), not on the projector.
        Assert.True(open.Vm.IsNamePlateActive);
        Assert.Null(open.Vm.Projection.NamePlate);
        Assert.Null(live.NamePlate);
        Assert.Contains("OBS", open.Vm.StatusText);

        // The same plate, not marked: the projector shows it.
        Click(open, check);
        Click(open, InTool<Button>(open, "PlatesBody", "PlateShowButton"));
        Assert.Equal("Ana Ruiz", live.NamePlate?.Name);
    }

    [AvaloniaFact]
    public void The_box_of_all_plates_keeps_every_one_off_the_projector_and_takes_the_choice_of_each()
    {
        using var open = new OpenWindow();
        // Tall enough for the list under the form.
        open.Window.Height = 1100;
        ChooseTool(open, "TabPlates");
        var all =InTool<CheckBox>(open, "PlatesBody", "AllStreamOnlyCheck");
        var each = InTool<CheckBox>(open, "PlatesBody", "PlateStreamOnlyCheck");
        var live = open.Named<Controls.ProjectedView>("LiveView").SlideView;
        open.Vm.NamePlateName = "Ana Ruiz";
        Assert.True(each.IsEnabled);

        Click(open, all);
        Assert.True(open.Vm.AllNamePlatesStreamOnly);
        Assert.False(each.IsEnabled);

        Click(open, InTool<Button>(open, "PlatesBody", "PlateShowButton"));
        Assert.True(open.Vm.IsNamePlateActive);
        Assert.Null(live.NamePlate);

        // A plate on the screen follows the box at once.
        Click(open, all);
        Assert.Equal("Ana Ruiz", live.NamePlate?.Name);
        Assert.True(each.IsEnabled);
    }

    [AvaloniaFact]
    public void A_saved_plate_for_the_stream_says_so_in_the_list()
    {
        using var open = new OpenWindow();
        open.Window.Height = 1100;
        open.Vm.NamePlateName = "Luis Gómez";
        open.Vm.NamePlateStreamOnly = true;
        open.Vm.SaveNamePlateCommand.Execute(null);
        ChooseTool(open, "TabPlates");

        var list = InTool<ListBox>(open, "PlatesBody", "SavedPlatesList");
        Dispatcher.UIThread.RunJobs();
        var rows = open.Vm.SavedNamePlates.ToDictionary(p => p, p => list.ContainerFromItem(p)!);
        var notes = rows.ToDictionary(r => r.Key.Name,
            r => r.Value.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "sólo OBS").IsVisible);

        Assert.True(notes["Luis Gómez"]);
        Assert.All(notes.Where(n => n.Key != "Luis Gómez"), n => Assert.False(n.Value));
    }
}
