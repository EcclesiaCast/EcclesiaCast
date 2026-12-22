using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Remote;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Remote;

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
    public void The_stream_page_gets_a_ready_design_as_a_clear_picture_and_loses_it_when_the_plate_goes()
    {
        // What the server answers for /api/placa and puts in the state of the
        // plates page (the TCP listener itself is left out: it would ask the
        // firewall of this computer). The Mac's program sets the drawing at start.
        var before = PlatformServices.PlateArt;
        PlatformServices.PlateArt = Controls.NamePlateArt.SavePng;
        try
        {
            using var open = new OpenWindow();
            var host = (IRemoteHost)open.Vm;
            var live = open.Named<Controls.ProjectedView>("LiveView").SlideView;
            var card = NamePlateStyle.Presets.Single(s => s.Design == NamePlateDesign.PhotoCard);
            Assert.Contains(card.Name, open.Vm.NamePlateStyleNames);
            Assert.True(open.Vm.IsProjecting);

            open.Vm.NamePlateName = "Ana Ruiz";
            open.Vm.NamePlateStyleName = card.Name;
            open.Vm.NamePlateStreamOnly = true;
            open.Vm.ShowNamePlateCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();

            // Off the projector, on the stream: as a picture of the design.
            Assert.Null(live.NamePlate);
            Assert.Equal("arte", host.GetOutput(OutputChannel.Plates).PlateImage);
            var first = host.GetNamePlateFile();
            Assert.NotNull(first);
            Assert.Equal(first, host.GetNamePlateFile()); // asked again, not drawn again

            using (var stream = File.OpenRead(first!))
            using (var picture = Avalonia.Media.Imaging.WriteableBitmap.Decode(stream))
            {
                // The card's width, as WPF draws it; the corner above the card is clear.
                Assert.Equal(card.Width > 0 ? card.Width : 780, picture.PixelSize.Width);
                using var frame = picture.Lock();
                var corner = new byte[4];
                System.Runtime.InteropServices.Marshal.Copy(frame.Address, corner, 0, 4);
                Assert.Equal(0, corner[3]);
            }

            // Another plate: a new picture, and the old one is not left behind.
            open.Vm.NamePlateName = "Luis Gómez";
            open.Vm.ShowNamePlateCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();
            var second = host.GetNamePlateFile();
            Assert.NotEqual(first, second);
            Assert.False(File.Exists(first));

            // The plate goes: the page has no picture to ask for.
            open.Vm.HideNamePlateCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(host.GetNamePlateFile());
            Assert.Equal(string.Empty, host.GetOutput(OutputChannel.Plates).PlateImage);
            File.Delete(second!);
        }
        finally
        {
            PlatformServices.PlateArt = before;
        }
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
