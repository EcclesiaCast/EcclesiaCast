using System.Xml.Linq;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

public sealed partial class MainWindowTests
{
    /// <summary>
    /// Every button of WPF's top bar is in the Mac's, with its text, its
    /// tooltip, its name for screen readers and its shortcut. A button is
    /// found by its tooltip; the signs (emoji, ▾, ↻) are left out of the text,
    /// because the Mac draws some of them.
    /// </summary>
    [AvaloniaFact]
    public void The_top_bar_has_every_button_of_the_WPF_one()
    {
        var wpf = WpfTopBarButtons();
        Assert.True(wpf.Count >= 13, "No se pudo leer la barra superior de MainWindow.xaml.");

        using var open = new OpenWindow();
        var ours = open.Named<Border>("TopBar").GetLogicalDescendants().OfType<Button>().ToList();

        var missing = new List<string>();
        foreach (var (text, tip, name, shortcut) in wpf)
        {
            // A tooltip with the logo's name in it: the fixed part, up to the name.
            var fixedTip = tip.Contains("StringFormat='")
                ? tip[(tip.IndexOf("StringFormat='", StringComparison.Ordinal) + 14)..tip.IndexOf("{0}", StringComparison.Ordinal)]
                : null;
            var row = ours.FirstOrDefault(b => fixedTip is null
                ? Equals(ToolTip.GetTip(b), tip)
                : TipText(b)?.StartsWith(fixedTip, StringComparison.Ordinal) == true);
            if (row is null)
            {
                if (!MacPending.Has(tip))
                    missing.Add($"falta el botón con la ayuda «{tip}»");
                continue;
            }

            if (name != AutomationProperties.GetName(row))
                missing.Add($"«{tip}»: el nombre para el lector de pantalla no es el mismo");

            // «Poner en vivo» has its text and shortcut in its states: another test.
            if (text is null)
                continue;
            if (Plain(text) != Plain(TextOf(row)))
                missing.Add($"«{tip}»: dice «{TextOf(row)}» y no «{text}»");
            if ((shortcut ?? "") != (ShortcutHint.GetText(row) ?? ""))
                missing.Add($"«{tip}»: el atajo no coincide");
        }

        Assert.True(missing.Count == 0, string.Join("\n", missing));
        Assert.Contains(open.Named<Border>("TopBar").GetLogicalDescendants().OfType<TextBlock>(), t => t.Text == "Salida:");
    }

    [AvaloniaFact]
    public void Go_live_says_what_it_will_do_and_the_buttons_light_up()
    {
        using var open = new OpenWindow();
        var goLive = open.Named<Button>("GoLiveButton");
        var text = goLive.GetLogicalDescendants().OfType<TextBlock>().Single(t => t.Name == "GoLiveText");

        // The sample projects its first slide.
        Assert.True(open.Vm.IsProjecting);
        Assert.Equal("Apagar salida", text.Text);
        Assert.Equal("Esc ×2", ShortcutHint.GetText(goLive));

        open.Vm.ToggleOutputCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        Assert.False(open.Vm.IsProjecting);
        Assert.Equal("Poner en vivo", text.Text);
        var dot = goLive.GetLogicalDescendants().OfType<Avalonia.Controls.Shapes.Ellipse>().Single();
        var dish = goLive.GetLogicalDescendants().OfType<PathIcon>().Single(i => i.Name == "DishIcon");
        Assert.True(dot.IsVisible);
        Assert.False(dish.IsVisible);

        // With «only the stream» the dish takes the place of the red dot.
        var screen = open.Vm.SelectedDisplay;
        open.Vm.SelectedDisplay = open.Vm.Displays.Single(d => d.BroadcastOnly);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Salir al aire en la transmisión", text.Text);
        Assert.False(dot.IsVisible);
        Assert.True(dish.IsVisible);
        open.Vm.SelectedDisplay = screen;
        Dispatcher.UIThread.RunJobs();

        var black = open.Named<Border>("TopBar").GetLogicalDescendants().OfType<Button>().First(b => Equals(b.Content, "Black"));
        Assert.DoesNotContain("lit", black.Classes);
        open.Vm.ToggleBlackCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        Assert.Contains("lit", black.Classes);
    }

    [AvaloniaFact]
    public void The_drop_downs_are_built_from_the_shared_rows()
    {
        using var open = new OpenWindow();

        var menu = MainWindow.MenuOf(TopBarMenus.Stage(open.Vm));
        var rows = TopBarMenus.Stage(open.Vm);

        Assert.Equal(rows.Count, menu.Items.Count);
        var title = Assert.IsType<MenuItem>(menu.Items[0]);
        Assert.Equal("Escenario", title.Header);
        Assert.False(title.IsEnabled);
        var ticked = menu.Items.OfType<MenuItem>().Where(m => m.IsChecked).Select(m => (string)m.Header!);
        Assert.Equal(rows.Where(r => r.IsChecked).Select(r => r.Header), ticked);
        Assert.Equal(rows.Count(r => r.Kind == MenuRowKind.Separator), menu.Items.OfType<Separator>().Count());
    }

    private static string? TipText(Button button) => ToolTip.GetTip(button) as string;

    /// <summary>What a button says: its text, or the texts inside it.</summary>
    private static string TextOf(Button button) => button.Content as string
        ?? string.Concat(button.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text));

    /// <summary>Letters, numbers and spaces only: the signs go.</summary>
    private static string Plain(string text) =>
        new string(text.Where(c => char.IsLetterOrDigit(c) || c == ' ').ToArray()).Trim();

    /// <summary>The buttons of WPF's top bar that have a tooltip: text, tooltip, name and shortcut.</summary>
    private static List<(string? Text, string Tip, string? Name, string? Shortcut)> WpfTopBarButtons()
    {
        XNamespace wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var root = Directory.GetParent(Directory.GetParent(RenderCases.Folder)!.FullName)!.FullName;
        var xaml = XDocument.Load(Path.Combine(root, "src", "EcclesiaCast.App", "MainWindow.xaml"));
        var content = xaml.Descendants(wpf + "Grid").First(g => (string?)g.Attribute(x + "Name") == "WindowContent");
        var bar = content.Elements(wpf + "Border").First(b => (string?)b.Attribute("Grid.Row") == "1");

        var buttons = new List<(string?, string, string?, string?)>();
        foreach (var button in bar.Descendants(wpf + "Button"))
        {
            var tip = (string?)button.Attribute("ToolTip")
                ?? (string?)button.Descendants(wpf + "TextBlock").FirstOrDefault()?.Attribute("Text");
            if (tip is null)
                continue;
            buttons.Add(((string?)button.Attribute("Content"), tip,
                (string?)button.Attribute("AutomationProperties.Name"),
                (string?)button.Attribute("{clr-namespace:EcclesiaCast.App.Controls}ShortcutHint.Text")));
        }

        return buttons;
    }
}
