using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Xunit;

namespace EcclesiaCast.Desktop.Tests;

public sealed partial class MainWindowTests
{
    /// <summary>The countdown that runs is handled from the bar below, as in WPF.</summary>
    [AvaloniaFact]
    public void A_running_countdown_is_paused_and_stopped_from_the_status_bar()
    {
        using var open = new OpenWindow();
        var bar = open.Window.FindControl<Border>("CountdownStatus")!;
        Assert.False(bar.IsVisible);

        open.Vm.StartPanelCountdownCommand.Execute("3");
        ScreenBenchTests.Settle();

        Assert.True(bar.IsVisible);
        Button Shown(string content) =>
            Assert.Single(bar.GetVisualDescendants().OfType<Button>(), b => b.IsVisible && Equals(b.Content, content));
        foreach (var label in new[] { "−10 s", "+10 s", "+30 s", "+1 min", "⚙" })
            Assert.NotNull(Shown(label).Command);

        Click(Shown("⏸ Pausar"));
        Assert.True(open.Vm.IsCountdownPaused);
        Click(Shown("▶ Seguir"));
        Assert.False(open.Vm.IsCountdownPaused);

        Click(Shown("✕"));
        Assert.False(bar.IsVisible);

        static void Click(Button button)
        {
            ((ICommand)button.Command!).Execute(button.CommandParameter);
            ScreenBenchTests.Settle();
        }
    }
}
