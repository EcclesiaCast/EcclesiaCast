using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The label and the QR link of a plate, in the «Placas» tab (batch 28m).</summary>
public sealed partial class MainWindowTests
{
    [AvaloniaFact]
    public void The_label_box_shows_only_for_the_designs_that_draw_it_and_the_label_goes_to_the_screen()
    {
        using var open = new OpenWindow();
        open.Window.Height = 1100;
        ChooseTool(open, "TabPlates");
        var label = InTool<TextBox>(open, "PlatesBody", "PlateTagBox");
        var live = open.Named<Controls.ProjectedView>("LiveView").SlideView;

        // The classic plate has no third line.
        open.Vm.NamePlateStyleName = NamePlateStyle.Classic.Name;
        Dispatcher.UIThread.RunJobs();
        Assert.False(label.IsVisible);

        open.Vm.NamePlateStyleName = NamePlateStyle.Presets.Single(s => s.Design == NamePlateDesign.PhotoCard).Name;
        Dispatcher.UIThread.RunJobs();
        Assert.True(label.IsVisible);

        open.Vm.NamePlateName = "María González";
        Focused(label);
        Type(open, "Ministerio de alabanza");
        Assert.Equal("Ministerio de alabanza", open.Vm.NamePlateTag);

        Click(open, InTool<Button>(open, "PlatesBody", "PlateShowButton"));
        ScreenBenchTests.Settle();

        Assert.Equal("Ministerio de alabanza", live.NamePlate?.Tag);
        var drawn = live.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
        Assert.Contains("MINISTERIO DE ALABANZA", drawn);

        // «Limpiar» empties it too, and the next plate does not carry it.
        Click(open, InTool<Button>(open, "PlatesBody", "PlateClearButton"));
        Assert.Equal(string.Empty, label.Text ?? string.Empty);
    }

    [AvaloniaFact]
    public void The_link_box_shows_only_for_the_social_design_and_its_qr_code_goes_to_the_screen()
    {
        using var open = new OpenWindow();
        open.Window.Height = 1100;
        ChooseTool(open, "TabPlates");
        var link = InTool<TextBox>(open, "PlatesBody", "PlateLinkBox");
        var live = open.Named<Controls.ProjectedView>("LiveView").SlideView;

        open.Vm.NamePlateStyleName = NamePlateStyle.Presets.Single(s => s.Design == NamePlateDesign.Message).Name;
        Dispatcher.UIThread.RunJobs();
        Assert.False(link.IsVisible);

        open.Vm.NamePlateStyleName = NamePlateStyle.Presets.Single(s => s.Design == NamePlateDesign.Social).Name;
        Dispatcher.UIThread.RunJobs();
        Assert.True(link.IsVisible);

        open.Vm.NamePlateName = "@somos.ecclesiacast";
        Focused(link);
        Type(open, "https://ecclesiacast.org");
        Assert.Equal("https://ecclesiacast.org", open.Vm.NamePlateLink);

        Click(open, InTool<Button>(open, "PlatesBody", "PlateShowButton"));
        ScreenBenchTests.Settle();

        Assert.Equal("https://ecclesiacast.org", live.NamePlate?.Link);
        Assert.Single(live.GetVisualDescendants().OfType<Viewbox>().Where(v => v.Width == 220));

        // Saved with the plate, and the link comes back when it is edited.
        open.Vm.SaveNamePlateCommand.Execute(null);
        var saved = open.Vm.SavedNamePlates.First(p => p.Name == "@somos.ecclesiacast");
        Assert.Equal("https://ecclesiacast.org", saved.Link);
        open.Vm.EditSavedNamePlateCommand.Execute(saved);
        Assert.Equal("https://ecclesiacast.org", link.Text);
    }
}
