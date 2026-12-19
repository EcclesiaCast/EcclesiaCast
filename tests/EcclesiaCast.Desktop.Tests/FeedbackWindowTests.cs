using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Feedback;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Platform.Mac;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>«¿Nos dejás tu correo?» and what the usage summary of a Mac says about the computer.</summary>
public sealed class FeedbackWindowTests
{
    [AvaloniaFact]
    public void Sending_without_an_address_asks_for_one_once_and_add_goes_to_the_box()
    {
        var sent = new List<FeedbackMessage>();
        var form = new FeedbackViewModel(
            new MemorySettings(), FeedbackReason.Menu, "resumen",
            message =>
            {
                sent.Add(message);
                return Task.FromResult(true);
            })
        {
            AsksForEmail = true,
            ThanksPause = TimeSpan.Zero,
        };
        var window = new FeedbackWindow(form);
        window.Show();
        window.FindControl<TextBox>("CommentBox")!.Text = "Anda muy bien";
        Dispatcher.UIThread.RunJobs();

        Click(window, "SendButton");
        var ask = window.FindControl<Border>("EmailAsk")!;
        var buttons = window.FindControl<StackPanel>("BottomButtons")!;
        Assert.True(ask.IsVisible);
        Assert.False(buttons.IsVisible);
        Assert.True(window.FindControl<Button>("AddEmailButton")!.IsDefault);
        Assert.Empty(sent);
        ScreenBenchTests.Save(window.CaptureRenderedFrame()!, "comentarios-correo");

        Click(window, "AddEmailButton");
        Assert.False(ask.IsVisible);
        Assert.True(buttons.IsVisible);
        Assert.True(window.FindControl<TextBox>("EmailBox")!.IsFocused);

        // Asked once: «Enviar» again sends as it is.
        Click(window, "SendButton");
        Assert.Single(sent);
    }

    private static void Click(Window window, string name)
    {
        window.FindControl<Button>(name)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    [Fact]
    public void The_video_card_is_read_from_what_system_profiler_says()
    {
        const string profile = """
            Graphics/Displays:

                Apple M2:

                  Chipset Model: Apple M2
                  Type: GPU
                  Displays:
                    Color LCD:
                      Resolution: 2560 x 1664
            """;

        Assert.Equal(["Apple M2"], MacComputerInfo.VideoCardsIn(profile.ReplaceLineEndings("\n")));
    }

    [Fact]
    public void The_computer_is_told_with_the_screens_and_never_fails()
    {
        var screens = new[] { new DisplayInfo("A", 0, 0, 1920, 1080, true) };

        var lines = MacComputerInfo.Read(screens).Lines().ToList();

        Assert.Contains(lines, l => l.StartsWith("Procesador: ", StringComparison.Ordinal));
        Assert.Contains("Pantallas (1): 1920×1080 (principal)", lines);
    }
}
