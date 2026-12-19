using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Views;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>«Color o degradé…»: what the window answers and how the screen draws it.</summary>
public sealed class BackgroundFillWindowTests
{
    [AvaloniaFact]
    public void Enter_takes_the_gradient_it_started_from_and_escape_nothing()
    {
        var current = new BackgroundFill("#14532D", "#052E16", 45);
        var accept = new BackgroundFillWindow("la Biblia", current, "#FFFFFF");
        var accepted = DialogKeyTests.Open(accept);
        DialogKeyTests.Hit(accept, PhysicalKey.Enter);
        Assert.True(accepted());
        Assert.Equal(current.Format(), accept.Fill!.Format());

        var cancel = new BackgroundFillWindow("la Biblia", current, null);
        var cancelled = DialogKeyTests.Open(cancel);
        DialogKeyTests.Hit(cancel, PhysicalKey.Escape);
        Assert.True(cancelled());
        Assert.Null(cancel.Fill);
    }

    [AvaloniaFact]
    public void A_gradient_is_drawn_from_one_colour_to_the_other_and_a_plain_colour_alone()
    {
        var gradient = Assert.IsType<LinearGradientBrush>(
            BackgroundBrush.Of(new BackgroundFill("#0B1A33", "#1E3A8A", 90)));
        Assert.Equal(2, gradient.GradientStops.Count);
        Assert.Equal(0, gradient.StartPoint.Point.Y, 6);
        Assert.Equal(1, gradient.EndPoint.Point.Y, 6);

        var plain = Assert.IsType<SolidColorBrush>(BackgroundBrush.Of(new BackgroundFill("#7F1D1D")));
        Assert.Equal(Color.Parse("#7F1D1D"), plain.Color);
    }
}
