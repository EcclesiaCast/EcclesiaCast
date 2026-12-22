using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;
using Avalonia.Threading;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The sermon designer's «Versículos» tab and its slide list on the Mac (tanda
/// 28n-bis): what WPF's designer does with them (SongDesignerWindow.Verses.cs,
/// SlideList.cs). Headless, in memory, with no clock.
/// </summary>
public sealed class SongDesignerVersesWindowTests
{
    private static IReadOnlyList<BibleVerseResult> Verses(BibleReference r, string version = "RVR") =>
        [.. Enumerable.Range(r.VerseStart ?? 1, Math.Max(0, (r.VerseEnd ?? r.VerseStart ?? 1) - (r.VerseStart ?? 1) + 1))
            .Select(v => new BibleVerseResult(r.BookNumber, "Juan", r.Chapter, v, $"{version} {r.Chapter}:{v}"))];

    private static BibleReference? Read(string text)
    {
        var m = Regex.Match(text.Trim(), @"^Juan (\d+):(\d+)(?:-(\d+))?$");
        return m.Success
            ? new BibleReference(43, int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value),
                m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : int.Parse(m.Groups[2].Value))
            : null;
    }

    private static SermonLook Look(Queue<VersesRequest?> answers, List<string>? titles = null) => new()
    {
        Choices = _ => [],
        ChooseLook = _ => null,
        EditTheme = _ => DesignerSamples.SermonTheme(),
        BibleTheme = new SlideTheme { Name = "Biblia", FontFamily = "Georgia", TextColor = "#EEEEEE" },
        Version = "RVR",
        AskVerses = (title, _, _, _) =>
        {
            titles?.Add(title);
            return answers.Count > 0 ? answers.Dequeue() : null;
        },
        ReadPassage = Read,
        GetVerses = r => Verses(r),
        GetVersesIn = (r, version) => version == "NTV" ? Verses(r, "NTV") : [],
    };

    internal static (SongDesignerWindow Window, SongDesignerViewModel Vm, Song Song) Open(
        int select = 0, bool bible = true, params VersesRequest?[] answers)
    {
        var sermon = DesignerSamples.Sermon();
        var vm = new SongDesignerViewModel(sermon, DesignerSamples.SermonTheme(), new FakeColorPicker(), SampleFonts.Two(),
            bible ? Look(new Queue<VersesRequest?>(answers)) : null);
        var window = new SongDesignerWindow(vm, select);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, vm, sermon);
    }

    internal static T Named<T>(Window window, string name) where T : Control => window.FindControl<T>(name)!;

    private static void Click(Window window, string name) =>
        Named<Button>(window, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static string[] Lines(Window window) =>
        [.. Named<ListBox>(window, "VersesList").Items.Cast<VerseItem>().Select(i => i.Text)];

    [AvaloniaFact]
    public void The_tab_is_there_only_on_a_verse_slide_and_leaving_it_goes_back_to_Texto()
    {
        var (window, _, _) = Open(select: 0);
        var pill = Named<RadioButton>(window, "VersesSectionPill");
        var list = Named<ListBox>(window, "SlidesList");

        Assert.False(pill.IsVisible);

        list.SelectedIndex = 3; // the verse
        Dispatcher.UIThread.RunJobs();
        Assert.True(pill.IsVisible);
        pill.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(Named<ListBox>(window, "VersesList").IsEffectivelyVisible);

        list.SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();
        Assert.False(pill.IsVisible);
        Assert.True(Named<RadioButton>(window, "TextSectionPill").IsChecked);
        window.Close();
    }

    [AvaloniaFact]
    public void Add_passage_puts_the_verses_after_the_chosen_slide_and_lists_them()
    {
        var (window, vm, _) = Open(select: 1, answers: new VersesRequest("Juan 3:16-17"));

        Click(window, "AddPassageButton");
        Dispatcher.UIThread.RunJobs();

        var list = Named<ListBox>(window, "SlidesList");
        Assert.Equal(6, vm.SlideCount);
        Assert.Equal(6, list.ItemCount);
        Assert.Equal(2, list.SelectedIndex);
        Assert.Equal("RVR 3:16", vm.BuildSlide(2).MainText);
        // The sample's verse of Efesios, written by hand, is read back as a passage of its own (as WPF does).
        Assert.Equal(["Juan 3:16-17  ·  RVR  ·  formato del sermón", "3:16  RVR 3:16", "3:17  RVR 3:17"], Lines(window).Take(3));
        Assert.StartsWith("Efesios 2:8", Lines(window)[3], StringComparison.Ordinal);
        Assert.Equal(2, ((VerseItem)Named<ListBox>(window, "VersesList").SelectedItem!).Row.Slide);
        Assert.True(Named<RadioButton>(window, "VersesSectionPill").IsVisible);
        Assert.True(Named<Button>(window, "RemoveVersesButton").IsEnabled);
        Assert.True(Named<RadioButton>(window, "SermonLookRadio").IsChecked);
        window.Close();
    }

    [AvaloniaFact]
    public void The_new_slide_row_for_verses_asks_the_passage_when_there_is_a_Bible_and_writes_by_hand_when_not()
    {
        var (window, vm, _) = Open(select: 0, answers: new VersesRequest("Juan 3:16"));

        window.SermonFormatRows().Single(r => r.Header == "Versículos de la Biblia…").Click!();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(5, vm.SlideCount);
        Assert.Equal("RVR 3:16", vm.BuildSlide(1).MainText);
        window.Close();

        var (plain, plainVm, _) = Open(select: 0, bible: false);
        plain.SermonFormatRows().Single(r => r.Header == "Versículos de la Biblia…").Click!();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(5, plainVm.SlideCount);
        Assert.Equal("Versículo", plainVm.SlideLabel(1));
        Assert.False(Named<Button>(plain, "AddPassageButton").IsEnabled);
        Assert.Equal("No hay una Biblia instalada", ToolTip.GetTip(Named<Button>(plain, "AddPassageButton")));
        plain.Close();
    }

    [AvaloniaFact]
    public void Taking_out_a_passage_and_the_look_radios_work_on_the_chosen_one()
    {
        var (window, vm, _) = Open(select: 1, answers: new VersesRequest("Juan 3:16-18"));
        Click(window, "AddPassageButton");
        Dispatcher.UIThread.RunJobs();

        Named<RadioButton>(window, "BibleLookRadio").IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(VerseLook.Bible, vm.Passages.Single(p => p.BookNumber == 43).Look);
        Assert.Contains("formato de la Biblia", Lines(window)[0]);
        Assert.True(Named<RadioButton>(window, "BibleLookRadio").IsChecked);

        // With a slide chosen «Sacar» takes out only that slide; with the passage chosen, all of it.
        Click(window, "RemoveVersesButton");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, vm.Passages.Single(p => p.BookNumber == 43).Slides.Count);
        Named<ListBox>(window, "VersesList").SelectedIndex = 0;
        Dispatcher.UIThread.RunJobs();
        Click(window, "RemoveVersesButton");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Efesios", Assert.Single(vm.Passages).BookName);
        Assert.Equal(4, vm.SlideCount);
        Assert.StartsWith("Efesios 2:8", Lines(window)[0], StringComparison.Ordinal);

        // Only the Efesios passage is left: taking it out leaves the list saying how to add one.
        Named<ListBox>(window, "VersesList").SelectedIndex = 0;
        Dispatcher.UIThread.RunJobs();
        Click(window, "RemoveVersesButton");
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(vm.Passages);
        Assert.Equal(3, vm.SlideCount);
        Assert.Equal(["Este sermón todavía no tiene versículos de la Biblia. «➕ Agregar pasaje…» los suma."], Lines(window));
        Assert.False(Named<Button>(window, "RemoveVersesButton").IsEnabled);
        window.Close();
    }

    [AvaloniaFact]
    public void Choosing_a_line_goes_to_its_slide_and_one_more_after_brings_the_next_verse()
    {
        var (window, vm, _) = Open(select: 1, answers: new VersesRequest("Juan 3:16-17"));
        Click(window, "AddPassageButton");
        Dispatcher.UIThread.RunJobs();
        var verses = Named<ListBox>(window, "VersesList");

        verses.SelectedIndex = 2; // the second verse
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(3, Named<ListBox>(window, "SlidesList").SelectedIndex);

        Click(window, "OneAfterButton");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Juan 3:16-18", vm.Passages.Single(p => p.BookNumber == 43).Reference);
        Assert.Equal(7, vm.SlideCount);
        window.Close();
    }

}
