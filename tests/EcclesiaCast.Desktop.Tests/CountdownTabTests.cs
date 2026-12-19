using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Controls;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The tab «Cuenta regresiva» of the text tools.</summary>
public sealed partial class MainWindowTests
{
    [AvaloniaFact]
    public void The_countdown_tab_fills_itself_when_opened()
    {
        using var open = new OpenWindow();

        ChooseTool(open, "TabCountdown");

        var tab = open.Named<CountdownTab>("CountdownBody");
        Assert.True(tab.IsVisible);
        foreach (var list in new[] { "CountdownEndList", "CountdownBackdropList", "CountdownPlaceList" })
            Assert.NotNull(tab.FindControl<ComboBox>(list)!.SelectedItem);
    }

    [AvaloniaFact]
    public void A_countdown_only_on_the_stream_is_not_drawn_on_the_screens()
    {
        var view = new SlideView();
        view.Countdown = Countdown.ForMinutes(5, DateTimeOffset.Now, "Falta poco", "") with { OnScreen = false };

        Assert.False(view.FindControl<Control>("CountdownLayer")!.IsVisible);

        view.Countdown = Countdown.ForMinutes(5, DateTimeOffset.Now, "Falta poco", "");
        Assert.True(view.FindControl<Control>("CountdownLayer")!.IsVisible);
    }

    [AvaloniaFact]
    public void More_time_does_not_fade_the_countdown_in_again()
    {
        var view = new SlideView();
        var window = new Window { Content = view };
        window.Show();
        var now = DateTimeOffset.Now;
        view.Countdown = Countdown.ForMinutes(5, now, "Falta poco", "");
        view.AnimateTransitions = true;
        var layer = view.FindControl<Control>("CountdownLayer")!;
        var lowest = 1.0;
        layer.PropertyChanged += (_, e) =>
        {
            if (e.Property == Avalonia.Visual.OpacityProperty)
                lowest = Math.Min(lowest, layer.Opacity);
        };

        view.Countdown = view.Countdown!.AddTime(TimeSpan.FromSeconds(30), now);
        ScreenBenchTests.Settle();

        Assert.Equal(1, lowest);
        window.Close();
    }
}
