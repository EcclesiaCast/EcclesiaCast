using System.Xml.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Every button, text and tooltip of the six tabs of the text tools that came
/// in batch 21c is in the Mac's (Música and the frame are in
/// MainWindowTests.MediaContent.cs).
/// </summary>
public sealed partial class MainWindowTests
{
    private static readonly string[] TextTools =
        ["TabQuick", "TabOverlay", "TabPlates", "TabHighlight", "TabNotes", "TabTimes", "TabCountdown"];

    [AvaloniaFact]
    public void The_six_text_tools_have_every_text_of_WPF()
    {
        XNamespace wpfSpace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var tools = WpfWindow().Descendants(wpfSpace + "Border")
            .First(b => (string?)b.Attribute(x + "Name") == "ToolsPanel");
        var wpf = new List<(string Tab, string Text)>();
        foreach (var tab in TextTools)
        {
            var body = tools.Descendants().Single(e =>
                ((string?)e.Attribute("Visibility"))?.Contains($"ElementName={tab},") == true);
            var texts = WrittenTexts(body).Distinct().ToList();
            Assert.True(texts.Count >= 2, "No se pudo leer " + tab + " de MainWindow.xaml.");
            wpf.AddRange(texts.Select(t => (tab, t)));
        }

        using var open = new OpenWindow();
        // Tall enough for every row of every list to exist.
        open.Window.Height = 1400;
        MainWindowSamples.WriteQuickText(open.Vm);
        MainWindowSamples.ShowFootNotice(open.Vm);
        MainWindowSamples.WritePlate(open.Vm);
        MainWindowSamples.WriteHighlight(open.Vm);
        MainWindowSamples.ShowNotes(open.Vm);
        MainWindowSamples.RunTimes(open.Vm);

        var missing = new List<string>();
        foreach (var tab in TextTools)
        {
            open.Named<RadioButton>(tab).IsChecked = true;
            ScreenBenchTests.Settle();
            var panel = open.Named<Border>("ToolsPanel");
            var ours = TextsOf(panel).Select(Same).ToHashSet();
            // A text with a drawn sign in the middle reads as one.
            foreach (var row in panel.GetLogicalDescendants().OfType<StackPanel>())
                ours.Add(Same(string.Concat(row.Children.OfType<TextBlock>().Select(t => t.Text))));
            // The menu of a saved plate is built when it opens (WPF writes its four rows in its XAML).
            if (tab == "TabPlates" && open.Vm.SavedNamePlates.FirstOrDefault() is { } saved)
                foreach (var menuRow in NamePlateMenus.Saved(open.Vm, saved).Where(r => r.Kind == MenuRowKind.Item))
                    ours.Add(Same(menuRow.Header));

            missing.AddRange(wpf.Where(w => w.Tab == tab && !ours.Contains(Same(w.Text)) && !MacPending.Has(w.Text))
                .Select(w => $"{tab}: {w.Text}"));
        }

        Assert.True(missing.Count == 0, "Faltan: " + string.Join(" | ", missing));
    }
}
