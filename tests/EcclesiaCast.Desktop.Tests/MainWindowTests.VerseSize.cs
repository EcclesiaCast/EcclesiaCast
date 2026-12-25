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

    /// <summary>The words on the screen change at once, stay with the chapter and go back with another one.</summary>
    [AvaloniaFact]
    public void The_verse_on_the_screen_changes_size_and_keeps_it_for_its_chapter()
    {
        using var open = new OpenWindow();
        ReadJohnThree(open, section: false);
        var block = open.Window.GetVisualDescendants().OfType<Desktop.Controls.SlidesBlock>().Single();
        double Letters() => open.Vm.Projection.Slide is { } slide
            ? slide.Override?.FontSize ?? slide.Theme!.MaxFontSize
            : 0;
        var theme = Letters();

        Click(open, block.FindControl<Button>("BiggerVerseButton")!);
        Assert.Equal(Math.Round(theme * 1.1), Letters(), 3);

        // Another verse of the chapter, and back from words that are no verse.
        open.Vm.ProjectSlideCommand.Execute(open.Vm.Slides.First(s => s.Label == "3:17"));
        Assert.Equal(Math.Round(theme * 1.1), Letters(), 3);
        open.Vm.ToggleClearCommand.Execute(null);
        open.Vm.ToggleClearCommand.Execute(null);
        Assert.Equal(Math.Round(theme * 1.1), Letters(), 3);

        // The first verse of another chapter goes up at the theme's size.
        open.Vm.ProjectSlideCommand.Execute(open.Vm.Slides.Last(s => s.JumpTarget is not null));
        Dispatcher.UIThread.RunJobs();
        open.Vm.ProjectSlideCommand.Execute(open.Vm.Slides.First(s => s.JumpTarget is null));
        Dispatcher.UIThread.RunJobs();
        Assert.DoesNotContain("3:", LiveLabel(open), StringComparison.Ordinal);
        Assert.Equal(theme, Letters(), 3);
        Assert.False(open.Vm.IsVerseSizeChanged);
        Assert.Equal("100 %", block.FindControl<Button>("VerseSizeButton")!.Content);
    }

    /// <summary>
    /// The bar of the Bible, as WPF has it: under the title at 1366, beside it
    /// at 1920, with nothing cut or over the title, in every language.
    /// </summary>
    [AvaloniaTheory]
    [InlineData("es")]
    [InlineData("en")]
    [InlineData("it")]
    [InlineData("pt-BR")]
    [InlineData("qps-ploc")]
    public void The_bar_of_the_Bible_fits_in_every_language(string language)
    {
        using var _ = new LanguageSettingsTests.InLanguage(language);
        foreach (var (width, reading, dock) in new[]
                 {
                     (1366, false, Dock.Bottom), (1366, true, Dock.Bottom), (1920, false, Dock.Right),
                 })
        {
            using var open = new OpenWindow();
            open.Window.Width = width;
            open.Window.Height = 768;
            ReadJohnThree(open, section: reading);
            ScreenBenchTests.Settle();

            var block = open.Window.GetVisualDescendants().OfType<Desktop.Controls.SlidesBlock>().Single();
            var tools = block.FindControl<WrapPanel>("BibleGridTools")!;
            var title = block.FindControl<Control>("GridTitleLabel")!;
            Assert.Equal(dock, DockPanel.GetDock(tools));
            Assert.True(title.Bounds.Width > 40, $"{width}: título de {title.Bounds.Width}");
            Assert.False(tools.Bounds.Intersects(title.Bounds), $"{width}: los botones tapan el título");
            foreach (var part in tools.Children)
            {
                Assert.True(part.Bounds.Right <= tools.Bounds.Width + 0.5, $"{width}: cortado {part.Name}");
                // The made-up language is half as long again: reading at 1366 it may take a second line.
                Assert.True(language == "qps-ploc" || part.Bounds.Y < 15, $"{width}: {part.Name} pasó a otro renglón");
            }
        }
    }
}
