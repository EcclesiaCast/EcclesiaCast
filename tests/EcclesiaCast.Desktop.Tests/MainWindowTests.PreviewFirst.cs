using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>«Ver antes de proyectar», pressed with a mouse and keys in memory.</summary>
public sealed partial class MainWindowTests
{
    private static void ClickOn(OpenWindow open, Control control, int times = 1)
    {
        ScreenBenchTests.Settle();
        var at = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), open.Window)!.Value;
        for (var i = 0; i < times; i++)
        {
            open.Window.MouseDown(at, MouseButton.Left);
            open.Window.MouseUp(at, MouseButton.Left);
        }
        ScreenBenchTests.Settle();
    }

    private static Button SlideCardOf(OpenWindow open, SlideItemViewModel slide) =>
        open.Named<SlidesBlock>("SlideView").FindControl<ItemsControl>("SlideGrid")!
            .GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.DataContext, slide));

    [AvaloniaFact]
    public void With_preview_first_a_click_only_previews_and_a_double_click_or_Enter_projects()
    {
        using var open = WithMediaBar();
        var vm = open.Vm;
        vm.SelectedSong = vm.Songs.First();
        vm.PreviewBeforeProject = true;
        ScreenBenchTests.Settle();
        var first = vm.Slides[0];
        var second = vm.Slides[1];

        ClickOn(open, SlideCardOf(open, second));
        Assert.True(second.IsPreviewed);
        Assert.False(second.IsLive);

        ClickOn(open, SlideCardOf(open, first), times: 2);
        Assert.True(first.IsLive);

        // Enter on the marked card projects it, and held it goes no further.
        ClickOn(open, SlideCardOf(open, second));
        Assert.False(second.IsLive);
        SlideCardOf(open, second).Focus();
        open.Window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r");
        Dispatcher.UIThread.RunJobs();
        Assert.True(second.IsLive);
        var onScreen = vm.Slides.IndexOf(vm.Slides.Single(s => s.IsLive));
        open.Window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(onScreen, vm.Slides.IndexOf(vm.Slides.Single(s => s.IsLive)));
        open.Window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r");
    }

    [AvaloniaFact]
    public void With_preview_first_a_picture_waits_on_the_PREVIEW_until_a_double_click()
    {
        using var open = WithMediaBar();
        var vm = open.Vm;
        vm.PreviewBeforeProject = true;
        ScreenBenchTests.Settle();
        var waiting = vm.MediaItems.First(m => m.Type is MediaType.Image or MediaType.Video && m.Id != vm.LiveMediaId);
        var before = vm.LiveMediaId;

        ClickOn(open, MediaCardOf(open, waiting.Name));
        Assert.True(vm.HasPreviewChosenMedia);
        Assert.Equal(before, vm.LiveMediaId);
        Assert.True(open.Named<Border>("PreviewChosenBand").IsEffectivelyVisible);

        // Right after the first click on the same spot: this one is the second of a double click.
        ClickOn(open, MediaCardOf(open, waiting.Name));
        Assert.False(vm.HasPreviewChosenMedia);
        Assert.Equal(waiting.Id, vm.LiveMediaId);
    }

    [AvaloniaFact]
    public void Turned_on_from_the_box_with_the_PREVIEW_out_of_sight_it_asks()
    {
        using var open = WithMediaBar();
        var asked = new List<string>();
        open.Window.AskForPreview = (_, message, _) =>
        {
            asked.Add(message);
            return 0;
        };
        // The stage in place of the next slide, in a box of its own or behind a tab.
        open.Vm.PreviewShowsStage = true;
        open.Vm.MergedTab = 0;
        ScreenBenchTests.Settle();
        var box = open.Named<SlidesBlock>("SlideView").FindControl<CheckBox>("PreviewFirstCheck")!;

        ClickOn(open, box);

        Assert.True(open.Vm.PreviewBeforeProject);
        Assert.Single(asked);
        Assert.False(open.Vm.PreviewShowsStage);
        Assert.False(open.Vm.IsOutputMerged);

        // Turned off again, nothing is asked.
        ClickOn(open, box);
        Assert.False(open.Vm.PreviewBeforeProject);
        Assert.Single(asked);
    }
}
