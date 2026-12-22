using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;
using Avalonia.Threading;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;
using static EcclesiaCast.Desktop.Tests.SongDesignerVersesWindowTests;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The slide list of the song designer on the Mac (tanda 28n-bis): Supr, the
/// right click (and Control + click) with «Duplicar», «Eliminar» and the
/// format, and moving a slide, as WPF's designer does (SlideList.cs).
/// Headless, in memory, with no clock.
/// </summary>
public sealed class SongDesignerListWindowTests
{
    private static ListBoxItem ItemAt(Window window, int index) =>
        (ListBoxItem)Named<ListBox>(window, "SlidesList").ContainerFromIndex(index)!;

    private static void Press(Window window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPressQwerty(key, modifiers);
        window.KeyReleaseQwerty(key, modifiers);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Supr_on_the_list_deletes_the_chosen_slide_and_keeps_the_keyboard_on_the_next()
    {
        var (window, vm, _) = Open(select: 1);
        var list = Named<ListBox>(window, "SlidesList");
        ItemAt(window, 1).Focus();

        Press(window, PhysicalKey.Delete);

        Assert.Equal(3, vm.SlideCount);
        Assert.Equal(3, list.ItemCount);
        Assert.Equal(1, list.SelectedIndex);
        Assert.Equal("Texto", vm.SlideLabel(1));
        window.Close();
    }

    /// <summary>
    /// Holding Supr deletes one slide (WPF's IsRepeat), but letting it go away
    /// from the list must not leave the next press doing nothing.
    /// </summary>
    [AvaloniaFact]
    public void Supr_let_go_outside_the_list_does_not_stop_the_next_one()
    {
        var (window, vm, _) = Open(select: 1);
        ItemAt(window, 1).Focus();

        window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None);
        window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None); // held: no second slide goes
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(3, vm.SlideCount);

        Assert.True(Named<TextBox>(window, "ColorBox").Focus());
        window.KeyReleaseQwerty(PhysicalKey.Delete, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        ItemAt(window, 1).Focus();
        Press(window, PhysicalKey.Delete);
        Assert.Equal(2, vm.SlideCount);
        window.Close();
    }

    [AvaloniaFact]
    public void On_a_Mac_command_and_the_big_borrar_key_delete_the_slide_and_borrar_alone_does_not()
    {
        using var mac = CommandKey.Simulate(KeyModifiers.Meta);
        var (window, vm, _) = Open(select: 1);
        ItemAt(window, 1).Focus();

        Press(window, PhysicalKey.Backspace);
        Assert.Equal(4, vm.SlideCount);

        Press(window, PhysicalKey.Backspace, RawInputModifiers.Meta);
        Assert.Equal(3, vm.SlideCount);
        window.Close();
    }

    [AvaloniaFact]
    public void The_right_click_opens_the_menu_of_the_list_over_the_slide()
    {
        var (window, vm, _) = Open(select: 0);
        var list = Named<ListBox>(window, "SlidesList");
        var at = ItemAt(window, 2).TranslatePoint(new Point(20, 10), window)!.Value;

        TestMouse.Click(window, at, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2, list.SelectedIndex);
        Assert.NotNull(window.ListMenu);
        var rows = window.ListMenu!.Items.OfType<MenuItem>().Select(i => HeaderText(i.Header)).ToList();
        Assert.Equal(["Duplicar", "Eliminar", "Copiar formato de «Texto»"], rows.Take(3));
        Assert.StartsWith("Pegar formato", rows[3], StringComparison.Ordinal);
        Assert.Equal(4, vm.SlideCount);
        window.Close();
    }

    /// <summary>The words of a menu row (a row with a key beside it carries both in a panel).</summary>
    private static string HeaderText(object? header) => header switch
    {
        string s => s,
        TextBlock t => t.Text ?? string.Empty,
        DockPanel p => string.Join(string.Empty, p.Children.OfType<TextBlock>().Where(t => t.Opacity == 1).Select(t => t.Text)),
        _ => string.Empty,
    };

    [AvaloniaFact]
    public void The_key_beside_Eliminar_is_written_as_each_keyboard_says_it()
    {
        var (window, _, _) = Open(select: 0);
        window.OpenListMenu(ItemAt(window, 1));
        var delete = window.ListMenu!.Items.OfType<MenuItem>().ElementAt(1);
        Assert.Contains("Supr", ((DockPanel)delete.Header!).Children.OfType<TextBlock>().Select(t => t.Text));
        window.Close();

        using var mac = CommandKey.Simulate(KeyModifiers.Meta);
        var (onMac, _, _) = Open(select: 0);
        onMac.OpenListMenu(ItemAt(onMac, 1));
        var macDelete = onMac.ListMenu!.Items.OfType<MenuItem>().ElementAt(1);
        Assert.Contains("⌘ + borrar", ((DockPanel)macDelete.Header!).Children.OfType<TextBlock>().Select(t => t.Text));
        onMac.Close();
    }

    /// <summary>
    /// The menu comes only from the right click (ContextRequested), as in the
    /// other lists of the Mac: the list does not read Control + click by
    /// itself, so on a Mac that already takes it for the right click the menu
    /// never opens twice (rev-28n-bis).
    /// </summary>
    [AvaloniaFact]
    public void On_a_Mac_the_menu_comes_only_from_the_right_click_as_in_the_other_lists()
    {
        using var mac = CommandKey.Simulate(KeyModifiers.Meta);
        var (window, vm, _) = Open(select: 0);
        var at = ItemAt(window, 2).TranslatePoint(new Point(20, 10), window)!.Value;

        TestMouse.Click(window, at, MouseButton.Left, RawInputModifiers.Control);
        Dispatcher.UIThread.RunJobs();
        Assert.Null(window.ListMenu);

        TestMouse.Click(window, at, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();
        Assert.True(window.ListMenu!.IsOpen);
        Assert.Equal(4, vm.SlideCount);
        window.Close();
    }

    [AvaloniaFact]
    public void Duplicar_and_Eliminar_of_the_menu_work_on_the_slide_it_was_opened_over()
    {
        var (window, vm, _) = Open(select: 0);
        var list = Named<ListBox>(window, "SlidesList");

        window.OpenListMenu(ItemAt(window, 1));
        var rows = window.ListMenu!.Items.OfType<MenuItem>().ToList();
        rows[0].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(5, vm.SlideCount);
        Assert.Equal(2, list.SelectedIndex);
        Assert.Equal(vm.SlideLabel(1), vm.SlideLabel(2));
        Assert.Equal(vm.BuildSlide(1).MainText, vm.BuildSlide(2).MainText);

        window.OpenListMenu(ItemAt(window, 2));
        window.ListMenu!.Items.OfType<MenuItem>().ToList()[1].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(4, vm.SlideCount);
        window.Close();
    }

    [AvaloniaFact]
    public void Copying_the_format_of_a_slide_and_pasting_it_from_the_menu_keeps_the_words()
    {
        // A sermon with two titles: the format of the first goes to the second.
        var sermon = new Song
        {
            Title = "Dos títulos", IsSermon = true,
            Sections =
            [
                SermonSlides.Create(SermonFormat.Title, "#FFFFFF", "Uno"),
                SermonSlides.Create(SermonFormat.Title, "#FFFFFF", "Dos"),
            ],
        };
        sermon.Sections[0].Text = "Uno";
        sermon.Sections[1].Text = "Dos";
        var vm2 = new SongDesignerViewModel(sermon, DesignerSamples.SermonTheme(), new FakeColorPicker(), SampleFonts.Two());
        var window2 = new SongDesignerWindow(vm2, 0);
        window2.Show();
        Dispatcher.UIThread.RunJobs();
        vm2.SelectSlide(0);
        vm2.ApplyStyle(0, new SongStyleForm("Arial", 70, true, false, "#FF0000", HAlign.Left, VAlign.Top));

        window2.OpenListMenu(ItemAt(window2, 0));
        window2.ListMenu!.Items.OfType<MenuItem>().Single(i => HeaderText(i.Header).StartsWith("Copiar formato de", StringComparison.Ordinal))
            .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        window2.OpenListMenu(ItemAt(window2, 1));
        var paste = window2.ListMenu!.Items.OfType<MenuItem>()
            .Single(i => HeaderText(i.Header).StartsWith("Pegar formato de", StringComparison.Ordinal));
        Assert.True(paste.IsEnabled);
        paste.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("#FF0000", vm2.OverrideOf(1)!.TextColor);
        Assert.Equal("Dos", vm2.BuildSlide(1).MainText);
        window2.Close();
    }

    [AvaloniaFact]
    public void Moving_a_slide_reorders_the_list_and_chooses_it_where_it_landed()
    {
        var (window, vm, _) = Open(select: 0);
        var list = Named<ListBox>(window, "SlidesList");
        var first = vm.SlideLabel(0);

        window.MoveSlide(0, 2);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2, list.SelectedIndex);
        Assert.Equal(first, vm.SlideLabel(2));
        Assert.Equal(first, ((SongDesignerThumb)list.Items[2]!).Label);
        Assert.Equal(4, list.ItemCount);

        // Not a move: the same place, or one that is not there.
        window.MoveSlide(2, 2);
        window.MoveSlide(0, 9);
        Assert.Equal(first, vm.SlideLabel(2));
        window.Close();
    }

    [AvaloniaFact]
    public void Nothing_of_this_is_saved_until_Guardar()
    {
        var (window, vm, song) = Open(select: 1);
        var before = song.Sections.Select(s => (s.Label, s.Text)).ToList();

        window.DuplicateSlide(1);
        window.DeleteSlide(0);
        window.MoveSlide(0, 1);

        Assert.Equal(before, song.Sections.Select(s => (s.Label, s.Text)).ToList());
        Assert.False(vm.Saved);
        window.Close();
    }
}
