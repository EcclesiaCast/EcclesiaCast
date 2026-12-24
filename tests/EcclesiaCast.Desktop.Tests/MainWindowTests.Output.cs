using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Desktop.Controls;

namespace EcclesiaCast.Desktop.Tests;

public sealed partial class MainWindowTests
{
    [AvaloniaFact]
    public void Merged_the_tabs_switch_between_live_preview_and_stage()
    {
        using var open = new OpenWindow();
        var live = open.Named<Border>("LivePanel");
        var preview = open.Named<Border>("PreviewPanel");
        Assert.True(open.Vm.IsOutputMerged);
        Assert.True(live.IsVisible);
        Assert.False(preview.IsVisible);

        // The PREVIEW tab of the strip on show.
        // TRANSMISIÓN is there only where the program can show the stream.
        var tabs = live.GetVisualDescendants().OfType<RadioButton>().Where(t => t.IsVisible).ToList();
        Assert.Equal(3, tabs.Count);
        tabs[1].IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(1, open.Vm.MergedTab);
        Assert.False(live.IsVisible);
        Assert.True(preview.IsVisible);
        Assert.True(preview.GetVisualDescendants().OfType<ProjectedView>().Single().IsVisible);

        open.Vm.MergedTab = 2;
        Dispatcher.UIThread.RunJobs();
        Assert.True(open.Vm.PreviewIsStage);
        Assert.True(preview.GetVisualDescendants().OfType<StageView>().Single().IsVisible);
    }

    [AvaloniaFact]
    public void Split_both_boxes_show_with_their_titles_and_live_is_red_while_projecting()
    {
        using var open = new OpenWindow(split: true);
        Assert.False(open.Vm.IsOutputMerged);
        Assert.True(open.Named<Border>("LivePanel").IsVisible);
        Assert.True(open.Named<Border>("PreviewPanel").IsVisible);

        var frame = open.Named<Border>("LiveFrame");
        Assert.Contains("on", frame.Classes);
        open.Vm.ToggleOutputCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        Assert.DoesNotContain("on", frame.Classes);
    }

    [AvaloniaFact]
    public void The_video_controls_show_with_a_video_and_have_one_volume()
    {
        using var open = new OpenWindow(video: true);
        var live = open.Named<Border>("LivePanel");

        var texts = live.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
        Assert.Contains("0:42 / 3:10", texts);
        Assert.Contains("80 %", texts);
        // As in WPF the volume has no word: a button, the bar and the percent.
        Assert.DoesNotContain("Volumen", texts);
        Assert.Single(live.GetVisualDescendants().OfType<Slider>(), s => s.Maximum == 100);

        var play = live.GetVisualDescendants().OfType<Button>().Single(b => b.Classes.Contains("playpause"));
        Assert.Equal("⏸", play.Content);
        open.Vm.IsVideoPlaying = false;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("▶", play.Content);

        // Without a video they stay in their place, turned off, as in WPF (tanda Q: the box of
        // LIVE does not change its size going to the Bible); the volume, also the music's, works.
        open.Vm.HasVideoPlayback = false;
        Dispatcher.UIThread.RunJobs();
        Assert.True(open.Named<ContentControl>("LiveTransport").IsVisible);
        Assert.False(play.IsEffectivelyEnabled);
        Assert.False(live.GetVisualDescendants().OfType<Slider>().Single(s => s.Name == "TransportProgress").IsEffectivelyEnabled);
        Assert.False(live.GetVisualDescendants().OfType<Button>()
            .Single(b => (string?)Avalonia.Automation.AutomationProperties.GetName(b) == "Silenciar el video").IsEffectivelyEnabled);
        Assert.True(live.GetVisualDescendants().OfType<Slider>().Single(s => s.Maximum == 100).IsEffectivelyEnabled);
    }
}
