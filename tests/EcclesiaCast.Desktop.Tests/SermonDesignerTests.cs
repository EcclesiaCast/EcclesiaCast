using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Desktop.Views;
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
        Assert.Equal(SermonSlides.Formats.Select(f => f.Name), rows.Select(r => r.Header));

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
