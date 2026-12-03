using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using EcclesiaCast.Desktop.Platform;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The frame of the text tools: its seven tabs, open and folded (batch 21b).</summary>
public sealed partial class MainWindowTests
{
    private static List<RadioButton> ToolTabs(OpenWindow open) =>
        MainLayout.ToolTabs.Select(t => open.Named<RadioButton>(t.Name)).ToList();

    [AvaloniaFact]
    public void The_tools_have_their_seven_tabs_with_their_names_and_the_first_one_chosen()
    {
        using var open = new OpenWindow();
        var tabs = ToolTabs(open);

        Assert.Equal(
            ["Texto rápido", "Aviso al pie", "Placas de nombre", "Resaltar", "Notas", "Música", "Tiempos"],
            tabs.Select(t => (string)t.Content!));
        Assert.Equal(tabs.Select(AutomationProperties.GetName), tabs.Select(t => (string)t.Content!));
        Assert.True(tabs[0].IsChecked);
        Assert.All(tabs.Skip(1), t => Assert.False(t.IsChecked));
        Assert.All(tabs, t => Assert.False(string.IsNullOrEmpty(ToolTip.GetTip(t) as string)));

        // They go together: choosing one lets go of the other.
        Click(open, tabs[5]);
        Assert.True(tabs[5].IsChecked);
        Assert.False(tabs[0].IsChecked);
    }

    [AvaloniaFact]
    public void Folded_the_tabs_are_drawn_icons_and_a_click_opens_them_on_that_tab()
    {
        using var open = new OpenWindow();
        var tabs = ToolTabs(open);

        Click(open, open.Named<Button>("ToolsCollapseButton"));

        Assert.True(open.Window.Layout.ToolsCollapsed);
        Assert.False(open.Named<Panel>("ToolsBody").IsVisible);
        foreach (var tab in tabs)
        {
            var icon = Assert.IsType<PathIcon>(tab.Content);
            Assert.NotNull(icon.Data);
            Assert.Equal(MainLayout.ToolTabIconSize, icon.Width);
            // The name stays for screen readers and in the help.
            Assert.False(string.IsNullOrEmpty(AutomationProperties.GetName(tab)));
        }

        Click(open, tabs[5]);
        Dispatcher.UIThread.RunJobs();

        Assert.False(open.Window.Layout.ToolsCollapsed);
        Assert.True(tabs[5].IsChecked);
        Assert.Equal("Música", tabs[5].Content);
        Assert.True(open.Named<Panel>("ToolsBody").IsVisible);
    }

    [AvaloniaFact]
    public void On_the_Mac_the_help_of_Music_does_not_speak_of_Spotify()
    {
        using var mac = new OpenWindow(platform: new AvaloniaPlatformInfo());
        Assert.Equal(MainWindow.MusicTabTipWithoutPlayer, ToolTip.GetTip(mac.Named<RadioButton>("TabMusic")));

        using var windows = new OpenWindow();
        Assert.Contains("Spotify", (string)ToolTip.GetTip(windows.Named<RadioButton>("TabMusic"))!);
    }
}
