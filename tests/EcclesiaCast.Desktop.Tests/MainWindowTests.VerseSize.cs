using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>A− / A+ of the live verse (batch 28x), worked with the mouse.</summary>
public sealed partial class MainWindowTests
{
    private static void Click(OpenWindow open, Control control)
    {
        var at = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), open.Window)!.Value;
        TestMouse.Click(open.Window, at);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void The_three_buttons_change_the_size_of_the_live_verse_and_give_it_back()
    {
        using var open = new OpenWindow();
        ReadJohnThree(open, section: false);
        open.Window.Width = 1366;
        open.Window.Height = 768;
        ScreenBenchTests.Settle();

        var block = open.Window.GetVisualDescendants().OfType<Desktop.Controls.SlidesBlock>().Single();
        var smaller = block.FindControl<Button>("SmallerVerseButton")!;
        var size = block.FindControl<Button>("VerseSizeButton")!;
        var bigger = block.FindControl<Button>("BiggerVerseButton")!;
        foreach (var button in new[] { smaller, size, bigger })
        {
            Assert.True(button.IsEffectivelyVisible);
            Assert.True(button.IsEffectivelyEnabled);
            var corner = button.TranslatePoint(new Point(button.Bounds.Width, button.Bounds.Height), block)!.Value;
            Assert.True(corner.X <= block.Bounds.Width && corner.Y <= block.Bounds.Height, "Cortado: " + button.Name);
        }

        var normal = open.Vm.VerseSizeLabel;
        var plain = ((ISolidColorBrush)size.Foreground!).Color;

        Click(open, bigger);
        Assert.NotEqual(normal, open.Vm.VerseSizeLabel);
        Assert.Equal(open.Vm.VerseSizeLabel, size.Content);
        Assert.Equal(Color.Parse("#F0B842"), ((ISolidColorBrush)size.Foreground!).Color);
        Assert.Equal("3:16", LiveLabel(open));

        Click(open, size);
        Assert.Equal(normal, size.Content);
        Assert.Equal(plain, ((ISolidColorBrush)size.Foreground!).Color);

        Click(open, smaller);
        Assert.True(open.Vm.IsVerseSizeChanged);
        Click(open, bigger);
        Assert.False(open.Vm.IsVerseSizeChanged);
    }
}
