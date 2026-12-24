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
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>«Ver antes de proyectar», pressed with a mouse and keys in memory.</summary>
public sealed partial class MainWindowTests
{
    /// <summary>
    /// A click (or a double click with <paramref name="times"/> 2); with
    /// <paramref name="again"/>, the second press of a double click whose first
    /// was the previous click, at its same instant (<see cref="TestMouse"/>).
    /// </summary>
    private static void ClickOn(OpenWindow open, Control control, int times = 1, bool again = false)
    {
        ScreenBenchTests.Settle();
        var at = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), open.Window)!.Value;
        if (again)
            TestMouse.ClickAgain(open.Window, at);
        else if (times == 2)
            TestMouse.DoubleClick(open.Window, at);
        else
            TestMouse.Click(open.Window, at);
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
        ClickOn(open, MediaCardOf(open, waiting.Name), again: true);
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

    private static void EnterDown(OpenWindow open)
    {
        open.Window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r");
        Dispatcher.UIThread.RunJobs();
    }

    private static void EnterUp(OpenWindow open)
    {
        open.Window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r");
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Enter_held_on_a_card_not_marked_only_marks_it()
    {
        using var open = WithMediaBar();
        var vm = open.Vm;
        vm.SelectedSong = vm.Songs.First();
        vm.PreviewBeforeProject = true;
        ScreenBenchTests.Settle();
        var second = vm.Slides[1];
        SlideCardOf(open, second).Focus();

        EnterDown(open);
        EnterDown(open);
        EnterDown(open);
        Assert.True(second.IsPreviewed);
        Assert.False(second.IsLive);

        // Let go and pressed again, it projects.
        EnterUp(open);
        EnterDown(open);
        Assert.True(second.IsLive);
        EnterUp(open);
    }

    [AvaloniaTheory]
    [InlineData("LyricsSearchBox")]
    [InlineData("PreviewFirstCheck")]
    [InlineData("MediaNewTabButton")]
    [InlineData("MediaTabsList")]
    public void With_preview_first_Enter_somewhere_else_is_not_taken(string name)
    {
        using var open = WithMediaBar();
        var vm = open.Vm;
        vm.SelectedSong = vm.Songs.First();
        vm.PreviewBeforeProject = true;
        ScreenBenchTests.Settle();
        var second = vm.Slides[1];
        ClickOn(open, SlideCardOf(open, second));
        Assert.True(second.IsPreviewed);

        var control = open.Window.GetVisualDescendants().OfType<Control>().First(c => c.Name == name);
        if (control is ListBox list)
            control = list.ContainerFromIndex(0)!;
        Assert.True(control.Focus());
        var reached = false;
        control.AddHandler(InputElement.KeyDownEvent, (_, e) => reached |= e.Key == Key.Enter,
            Avalonia.Interactivity.RoutingStrategies.Tunnel);

        EnterDown(open);
        EnterUp(open);

        Assert.True(reached);
        Assert.False(second.IsLive);
    }

    [AvaloniaFact]
    public void With_preview_first_a_verse_button_waits_for_the_double_click()
    {
        using var open = new OpenWindow();
        var vm = open.Vm;
        MainWindowSamples.OpenBibleGrid(vm);
        vm.PreviewBeforeProject = true;
        ScreenBenchTests.Settle();
        var verse = open.Window.GetVisualDescendants().OfType<Button>()
            .Where(b => b.DataContext is VerseOption && b.IsEffectivelyVisible).ElementAt(1);

        ClickOn(open, verse);
        var marked = Assert.Single(vm.Slides, s => s.IsPreviewed);
        Assert.False(marked.IsLive);

        // Right after the first click on the same spot: the second of a double click.
        ClickOn(open, verse, again: true);
        Assert.True(marked.IsLive);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Turned_on_from_the_menu_it_asks_too_and_No_leaves_the_boxes_as_they_are(bool mac)
    {
        using var open = new OpenWindow(split: true, mac: mac);
        var asked = 0;
        open.Window.AskForPreview = (_, _, _) =>
        {
            asked++;
            return 1;
        };
        open.Vm.PreviewShowsStage = true;
        var row = open.Menu.Row(MenuRequest.PreviewFirst)!;

        // What a click on the row does, in the window or up in the Mac's bar: the tick, then the request.
        MacMenuBar.Click(row);
        Dispatcher.UIThread.RunJobs();
        Assert.True(open.Vm.PreviewBeforeProject);
        Assert.Equal(1, asked);
        Assert.True(open.Vm.PreviewShowsStage);

        // Off from the box under the slides, the tick follows, and on again asks again.
        open.Vm.PreviewBeforeProject = false;
        Dispatcher.UIThread.RunJobs();
        Assert.False(row.IsChecked);
        MacMenuBar.Click(row);
        Dispatcher.UIThread.RunJobs();
        Assert.True(open.Vm.PreviewBeforeProject);
        Assert.Equal(2, asked);
    }

    [AvaloniaFact]
    public void A_PREVIEW_left_on_the_stream_in_Windows_shows_the_next_slide_here_and_nothing_is_asked()
    {
        using var open = new OpenWindow(split: true);
        // A library brought from a computer where the PREVIEW was on «Transmisión».
        open.Vm.PreviewShowsBroadcast = true;
        var asked = 0;
        open.Window.AskForPreview = (_, _, _) => asked++;

        MacMenuBar.Click(open.Menu.Row(MenuRequest.PreviewFirst)!);
        Dispatcher.UIThread.RunJobs();

        Assert.True(open.Vm.PreviewIsNext);
        Assert.Equal(0, asked);
        open.Vm.PreviewShowsStage = true;
        Assert.True(open.Vm.PreviewIsStage);
        // What was chosen on the other computer stays for it.
        Assert.True(open.Vm.PreviewShowsBroadcast);
        Assert.False(open.Vm.PreviewIsBroadcast);
    }
}
