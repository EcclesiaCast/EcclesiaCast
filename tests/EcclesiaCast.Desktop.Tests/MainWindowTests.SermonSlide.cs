using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>Tanda 28n: «➕ Diapositiva» over a sermon asks its format first, as WPF's NewSlideButton_Click.</summary>
public sealed partial class MainWindowTests
{
    private static Button NewSlideButton(OpenWindow open) =>
        open.Named<SlidesBlock>("SlideView").FindControl<Button>("NewSlideButton")!;

    [AvaloniaFact]
    public void New_slide_over_a_sermon_asks_the_format_first()
    {
        using var open = new OpenWindow();
        var button = NewSlideButton(open);
        Assert.StartsWith("Agregar una diapositiva al final (en un sermón, eligiendo el formato)",
            ToolTip.GetTip(button) as string);

        MainWindowSamples.OpenSermons(open.Vm);
        Dispatcher.UIThread.RunJobs();
        var sermon = open.Vm.Slides.Count;
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        // Nothing is added yet: the menu of the formats opened over the button.
        Assert.Equal(sermon, open.Vm.Slides.Count);
        var rows = EcclesiaCast.Presentation.ViewModels.SlideMenus.SermonFormats(open.Vm, null);
        Assert.Equal(SermonSlides.Formats.Select(f => f.Name), rows.Select(r => r.Header));
    }
}
