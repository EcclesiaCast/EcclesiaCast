using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The song designer opened on a sermon (tanda 28n): what WPF's designer
/// shows and does with one (SongDesignerWindow.xaml.cs), on the Mac.
/// </summary>
public sealed class SermonDesignerTests
{
    private static (SongDesignerWindow Window, SongDesignerViewModel Vm, Song Sermon) Open(int select = 1)
    {
        var sermon = DesignerSamples.Sermon();
        var vm = new SongDesignerViewModel(sermon, DesignerSamples.SermonTheme(), new FakeColorPicker(), SampleFonts.Two());
        var window = new SongDesignerWindow(vm, select);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, vm, sermon);
    }

    private static T Named<T>(Window window, string name) where T : Control => window.FindControl<T>(name)!;

    [AvaloniaFact]
    public void A_sermon_has_its_title_its_marks_and_its_buttons_as_in_WPF()
    {
        var (window, _, _) = Open();

        Assert.Equal("Sermón: La gracia que alcanza", window.Title);
        Assert.True(Named<StackPanel>(window, "MarksPanel").IsVisible);
        Assert.Equal("Aplicar formato a las de este tipo", Named<Button>(window, "ApplyToAllButton").Content);
        Assert.StartsWith("Copia el formato (cuadros, letra, colores y lugares)",
            ToolTip.GetTip(Named<Button>(window, "ApplyToAllButton")) as string);
        Assert.StartsWith("Esta diapositiva vuelve a su formato",
            ToolTip.GetTip(Named<Button>(window, "ResetSlideButton")) as string);
        Assert.Equal("Texto principal", Named<ComboBox>(window, "BoxPicker").Items[0]);
        window.Close();
    }

    [AvaloniaFact]
    public void A_song_keeps_the_window_it_had()
    {
        var vm = new SongDesignerViewModel(
            DesignerSamples.Song(), DesignerSamples.SongTheme(), new FakeColorPicker(), SampleFonts.Two());
        var window = new SongDesignerWindow(vm, 1);

        Assert.Equal("Diseño de la canción", window.Title);
        Assert.False(Named<StackPanel>(window, "MarksPanel").IsVisible);
        Assert.Equal("Aplicar formato a todas", Named<Button>(window, "ApplyToAllButton").Content);
    }

    [AvaloniaFact]
    public void New_slide_offers_the_formats_and_puts_the_one_chosen_after_the_slide()
    {
        var (window, vm, _) = Open(select: 0);

        var rows = window.SermonFormatRows();
        // WPF's rows and order, with its names: «Versículos de la Biblia…» too (with no Bible it makes the slide to write by hand).
        Assert.Equal(SermonSlides.Formats.Select(f => f.Name), rows.Select(r => r.Header));
        Assert.Contains("Versículos de la Biblia…", rows.Select(r => r.Header));
        Assert.All(rows, r => Assert.Null(r.ToolTip));

        rows.Single(r => r.Header == "Título y puntos").Click!();
        Dispatcher.UIThread.RunJobs();

        var list = Named<ListBox>(window, "SlidesList");
        Assert.Equal(5, vm.SlideCount);
        Assert.Equal(1, list.SelectedIndex);
        Assert.Equal("Puntos", vm.SlideLabel(1));
        Assert.False(Named<TextBox>(window, "InlineEditor").IsVisible); // a format is not opened to write

        rows.Single(r => r.Header == "En blanco").Click!();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, list.SelectedIndex);
        Assert.True(Named<TextBox>(window, "InlineEditor").IsVisible); // «En blanco» is
        window.Close();
    }

    /// <summary>1.7.0: the window that asks for the title and the link is of batch 28x; until then nothing is added.</summary>
    [AvaloniaFact]
    public void An_announcement_with_a_QR_says_it_is_not_here_yet_and_adds_no_empty_slide()
    {
        using var notices = new ProgramTests.RecordingNotices();
        var (window, vm, _) = Open(select: 0);
        var before = vm.SlideCount;

        window.SermonFormatRows().Single(r => r.Header == "Anuncio con QR…").Click!();

        Assert.Equal([EcclesiaCast.Desktop.Services.NotOnMacYet.Message], notices.Shown);
        Assert.Equal(before, vm.SlideCount);
        window.Close();
    }

    [AvaloniaFact]
    public void The_bullets_mark_every_line_of_the_box()
    {
        var (window, vm, _) = Open(select: 2);

        window.FindControl<Button>("BulletsButton")!.RaiseEvent(
            new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        var editor = Named<TextBox>(window, "InlineEditor");
        Assert.True(editor.IsVisible);
        Assert.StartsWith(Bullets.Mark, editor.Text);
        window.Close();
        Assert.False(vm.Saved);
    }

    private static SermonLook LookCounting(Action retouched, SermonLookStart start = SermonLookStart.None) => new()
    {
        StartWith = start,
        Choices = pending => LookChoices.ForSermon(DesignerSamples.SermonTheme(), false, pending?.Design, []),
        ChooseLook = _ => null,
        EditTheme = _ => DesignerSamples.SermonTheme(),
        EditDesign = (_, _) =>
        {
            retouched();
            return null;
        },
    };

    [AvaloniaFact]
    public void Opened_from_the_main_window_it_has_the_design_buttons_and_retouches_when_asked()
    {
        var retouched = 0;
        var vm = new SongDesignerViewModel(DesignerSamples.Sermon(), DesignerSamples.SermonTheme(), new FakeColorPicker(),
            SampleFonts.Two(), LookCounting(() => retouched++));
        var window = new SongDesignerWindow(vm, 0);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.True(Named<StackPanel>(window, "SermonLookPanel").IsVisible);
        Assert.Equal("Retocar el diseño…", Named<TextBlock>(window, "RetouchButtonText").Text);
        Assert.StartsWith("Diseño", Named<TextBlock>(window, "LookButtonText").Text);
        Assert.Equal(0, retouched);

        Named<Button>(window, "RetouchButton").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, retouched);
        window.Close();
    }

    [AvaloniaFact]
    public void Retouch_from_the_right_click_opens_the_design_editor_when_the_window_is_on_screen()
    {
        var retouched = 0;
        var vm = new SongDesignerViewModel(DesignerSamples.Sermon(), DesignerSamples.SermonTheme(), new FakeColorPicker(),
            SampleFonts.Two(), LookCounting(() => retouched++, SermonLookStart.Theme));
        var window = new SongDesignerWindow(vm, 0);
        Assert.Equal(0, retouched);

        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(1, retouched);
        window.Close();
    }

    [AvaloniaFact]
    public void Without_the_main_window_there_are_no_design_buttons()
    {
        var (window, _, _) = Open();

        Assert.False(Named<StackPanel>(window, "SermonLookPanel").IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void The_words_of_a_verse_read_from_the_Bible_are_not_opened_to_write()
    {
        var sermon = DesignerSamples.Sermon();
        var verse = sermon.Sections[3];
        verse.SetOverride(verse.GetOverride()! with
        {
            Verses = new EcclesiaCast.Core.Presentation.SlideVerses("p1", 49, "Efesios", 2, 8, 8),
        });
        var vm = new SongDesignerViewModel(sermon, DesignerSamples.SermonTheme(), new FakeColorPicker(), SampleFonts.Two());
        var window = new SongDesignerWindow(vm, 3);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        window.FindControl<Button>("BulletsButton")!.RaiseEvent(
            new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.False(Named<TextBox>(window, "InlineEditor").IsVisible);
        window.Close();
    }
}
