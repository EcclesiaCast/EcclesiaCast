using Avalonia.Headless.XUnit;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>«Propiedades…» from the main window: what saving or cancelling does to the cards and to the screen.</summary>
public sealed partial class MainWindowTests
{
    private sealed class InspectorOf(Func<MediaItem, bool> edit) : IMediaInspector
    {
        public bool Edit(MediaItem item, IReadOnlyList<string> categories, IReadOnlyList<MediaItem> library, Func<string, int> tabBrightness) =>
            edit(item);

        public MediaTabRule? EditTabRule(string tab, MediaTabRule current, ref bool presentation, ref bool stream) => null;
    }

    [AvaloniaFact]
    public void The_properties_of_the_media_on_the_screen_reach_the_screen_and_its_card_when_saved()
    {
        using var open = new OpenWindow(inspector: new InspectorOf(item =>
        {
            item.Name = "Olas de noche";
            item.Brightness = -30;
            item.Tint = "#FF8000";
            item.TintStrength = 40;
            item.OffsetX = 0.1;
            return true;
        }));
        ScreenSamples.MainWindowSamples.OpenMediaBar(open.Vm);
        ScreenBenchTests.Settle();
        var before = open.Vm.Projection.Background;

        open.Vm.InspectMediaCommand.Execute(MediaCardOf(open, "Olas").DataContext);
        ScreenBenchTests.Settle();

        // Another object, or nothing on the screen would notice.
        var live = open.Vm.Projection.Background!;
        Assert.NotSame(before, live);
        Assert.Equal((-30d, "#FF8000", 40d, 0.1), (live.Brightness, live.Tint, live.TintStrength, live.OffsetX));
        Assert.Contains("live", MediaCardOf(open, "Olas de noche").Classes);
        Assert.DoesNotContain(open.Vm.MediaItems, m => m.Name == "Olas");
    }

    [AvaloniaFact]
    public void Another_media_saved_or_this_one_cancelled_leaves_the_screen_as_it_is()
    {
        var save = true;
        using var open = new OpenWindow(inspector: new InspectorOf(item =>
        {
            if (save)
                item.Brightness = -50;
            return save;
        }));
        ScreenSamples.MainWindowSamples.OpenMediaBar(open.Vm);
        ScreenBenchTests.Settle();
        var before = open.Vm.Projection.Background;
        Assert.NotNull(before);

        open.Vm.InspectMediaCommand.Execute(MediaCardOf(open, "Montañas").DataContext);
        save = false;
        open.Vm.InspectMediaCommand.Execute(MediaCardOf(open, "Olas").DataContext);
        ScreenBenchTests.Settle();

        Assert.Same(before, open.Vm.Projection.Background);
        Assert.Equal(0, before.Brightness);
        Assert.Equal(-50, open.Vm.MediaItems.Single(m => m.Name == "Montañas").Brightness);
    }
}
