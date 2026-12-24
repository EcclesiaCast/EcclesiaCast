using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EcclesiaCast.Desktop.Controls;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The keys that can spoil a service: held arrows, Ctrl+Z while writing, Supr.</summary>
public sealed partial class MainWindowTests
{
    private static ListBox SongListOf(OpenWindow open) =>
        open.Window.GetVisualDescendants().OfType<SongsTab>().First().FindControl<ListBox>("SongsList")!;

    private static void FocusSong(OpenWindow open, int index)
    {
        var list = SongListOf(open);
        list.SelectedIndex = index;
        ScreenBenchTests.Settle();
        list.ContainerFromIndex(index)!.Focus();
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void A_held_arrow_says_it_is_repeating_until_it_is_let_go()
    {
        using var open = new OpenWindow();
        open.Window.Focus();

        open.Window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        Assert.False(open.Window.IsKeyRepeating);
        open.Window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        Assert.True(open.Window.IsKeyRepeating);
        open.Window.KeyReleaseQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        open.Window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        Assert.False(open.Window.IsKeyRepeating);
    }

    [AvaloniaFact]
    public void Ctrl_Z_in_a_box_leaves_the_song_alone()
    {
        using var open = new OpenWindow();
        open.Vm.SlidesOrderLocked = false;
        open.Vm.DuplicateSlideCommand.Execute(open.Vm.Slides[0]);
        ScreenBenchTests.Settle();
        var slides = open.Vm.Slides.Count;

        var box = open.Window.GetVisualDescendants().OfType<SongsTab>().First().FindControl<TextBox>("SongSearchBox")!;
        box.Focus();
        Press(open, PhysicalKey.Z, RawInputModifiers.Control);
        Assert.Equal(slides, open.Vm.Slides.Count);

        CardOf(open, 0).Focus();
        Press(open, PhysicalKey.Z, RawInputModifiers.Control);
        Assert.Equal(slides - 1, open.Vm.Slides.Count);
    }

    [AvaloniaFact]
    public void Supr_on_a_card_deletes_that_slide_and_the_next_one_takes_the_keyboard()
    {
        using var open = new OpenWindow();
        // With the order locked (as it comes) the key asks first.
        using var notices = new AnsweringNotices(yes: true);
        var slides = open.Vm.Slides.Count;
        var second = open.Vm.Slides[2].PreviewText;
        CardOf(open, 1).Focus();

        Press(open, PhysicalKey.Delete);
        ScreenBenchTests.Settle();

        Assert.Equal(slides - 1, open.Vm.Slides.Count);
        Assert.Equal(second, open.Vm.Slides[1].PreviewText);
        Assert.Same(CardOf(open, 1), open.Window.FocusManager!.GetFocusedElement());
    }

    [AvaloniaFact]
    public void A_moved_slide_keeps_the_keyboard()
    {
        using var open = new OpenWindow();
        open.Vm.SlidesOrderLocked = false;
        var moved = open.Vm.Slides[0];

        open.Vm.MoveSlideTo(moved, 2);
        ScreenBenchTests.Settle();

        Assert.Same(CardOf(open, 1), open.Window.FocusManager!.GetFocusedElement());
    }

    [AvaloniaFact]
    public void Supr_on_the_song_list_asks_and_sends_to_the_bin()
    {
        using var open = new OpenWindow();
        using var notices = new AnsweringNotices(yes: true);
        var songs = open.Vm.Songs.Count;
        FocusSong(open, 0);
        var gone = open.Vm.Songs[0].Title;

        Press(open, PhysicalKey.Delete);
        ScreenBenchTests.Settle();

        Assert.Equal(["Mandar a la papelera"], notices.Titles.Select(t => t ?? "Mandar a la papelera"));
        Assert.Equal(songs - 1, open.Vm.Songs.Count);
        Assert.DoesNotContain(open.Vm.Songs, s => s.Title == gone);
        Assert.NotNull(open.Vm.SelectedSong);
    }

    [AvaloniaFact]
    public void Supr_in_the_search_box_or_answered_no_deletes_nothing()
    {
        using var open = new OpenWindow();
        using var notices = new AnsweringNotices(yes: false);
        var songs = open.Vm.Songs.Count;
        var box = open.Window.GetVisualDescendants().OfType<SongsTab>().First().FindControl<TextBox>("SongSearchBox")!;
        box.Focus();
        Press(open, PhysicalKey.Delete);
        Assert.Empty(notices.Titles);

        FocusSong(open, 0);
        Press(open, PhysicalKey.Delete);
        ScreenBenchTests.Settle();

        Assert.Single(notices.Titles);
        Assert.Equal(songs, open.Vm.Songs.Count);
    }
}
