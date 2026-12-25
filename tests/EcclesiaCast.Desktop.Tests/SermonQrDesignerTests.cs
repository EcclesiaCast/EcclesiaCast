using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>«Anuncio con QR…» of the sermon editor, and another link for a code already there (batch 28y).</summary>
public sealed class SermonQrDesignerTests
{
    private const string Link = "https://ecclesiacast.org/ofrendas";

    private static (SongDesignerWindow Window, SongDesignerViewModel Vm) Open()
    {
        var vm = new SongDesignerViewModel(
            DesignerSamples.Sermon(), DesignerSamples.SermonTheme(), new FakeColorPicker(), SampleFonts.Two());
        var window = new SongDesignerWindow(vm, 1);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, vm);
    }

    private static void ChooseQrFormat(SongDesignerWindow window)
    {
        window.SermonFormatRows().Single(r => r.Header == "Anuncio con QR…").Click!();
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void The_format_adds_the_slide_only_when_accepted()
    {
        var (window, vm) = Open();
        var count = vm.SlideCount;
        window.AskQr = () => null;
        ChooseQrFormat(window);
        Assert.Equal(count, vm.SlideCount);

        window.AskQr = () => new QrAnnouncementAnswer("Ofrendas", "Gracias", Link);
        ChooseQrFormat(window);

        Assert.Equal(count + 1, vm.SlideCount);
        Assert.Equal(Link, Assert.Single(vm.OverrideOf(2)!.TextBoxes, b => b.Qr).Text);
        Assert.Equal(2, window.FindControl<ListBox>("SlidesList")!.SelectedIndex);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("https://otro.org/pagar")]
    public void A_double_click_on_the_code_asks_for_another_link(string? typed)
    {
        var (window, vm) = Open();
        window.AskQr = () => new QrAnnouncementAnswer("Ofrendas", "", Link);
        ChooseQrFormat(window);
        var boxes = vm.OverrideOf(2)!.TextBoxes;
        var qr = boxes.ToList().FindIndex(b => b.Qr);
        window.FindControl<ComboBox>("BoxPicker")!.SelectedIndex = qr + 1;
        Dispatcher.UIThread.RunJobs();
        ScreenBenchTests.Settle();

        var asked = new List<string>();
        window.AskQrContent = current => { asked.Add(current); return typed; };
        var border = window.FindControl<Control>("BoxBorder")!;
        var middle = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), window)!.Value;
        TestMouse.Click(window, middle);
        TestMouse.ClickAgain(window, middle);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal([Link], asked);
        Assert.Equal(typed ?? Link, vm.OverrideOf(2)!.TextBoxes[qr].Text);
        Assert.False(window.FindControl<Control>("InlineEditor")!.IsVisible);
        window.Close();
    }

    /// <summary>Review of batch 28y: as WPF, the box says what it is and has no letter to change.</summary>
    [AvaloniaFact]
    public void The_box_of_the_code_has_its_name_and_no_letter_controls()
    {
        var (window, vm) = Open();
        window.AskQr = () => new QrAnnouncementAnswer("Ofrendas", "Gracias", Link);
        ChooseQrFormat(window);
        var picker = window.FindControl<ComboBox>("BoxPicker")!;
        var qr = vm.OverrideOf(2)!.TextBoxes.ToList().FindIndex(b => b.Qr);
        Control[] letters = [.. new[] { "FontCombo", "SizeField", "BoldToggle", "ItalicToggle", "ColorBox", "EmphasisFontCombo" }
            .Select(n => window.FindControl<Control>(n)!)];

        Assert.Equal("Código QR", picker.Items[qr + 1]);
        Assert.All(letters, c => Assert.True(c.IsEnabled));

        picker.SelectedIndex = qr + 1;
        Dispatcher.UIThread.RunJobs();
        Assert.All(letters, c => Assert.False(c.IsEnabled));

        // The text beside it has its own, but not the second letter, which is the slide's.
        picker.SelectedIndex = qr == 0 ? 2 : 1;
        Dispatcher.UIThread.RunJobs();
        Assert.All(letters.SkipLast(1), c => Assert.True(c.IsEnabled));
        Assert.False(letters[^1].IsEnabled);
        picker.SelectedIndex = qr + 1;
        picker.SelectedIndex = 0;
        Dispatcher.UIThread.RunJobs();
        Assert.All(letters, c => Assert.True(c.IsEnabled));
        window.Close();
    }
}
