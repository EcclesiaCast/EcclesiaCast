using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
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

    /// <summary>On the slide of a 3:2 LED the corners the diagonal does not join are halfway, as on 16:9 and in WPF.</summary>
    [AvaloniaTheory]
    [InlineData(1.5)]
    [InlineData(16.0 / 9)]
    public void The_diagonal_follows_the_shape_of_the_slide(double shape)
    {
        var theme = new Core.Themes.BackgroundFill("#000000", "#FFFFFF", 45).Over(Core.Themes.SlideTheme.Fallback);
        var brush = Assert.IsType<LinearGradientBrush>(BackgroundBrush.Of(theme, Brushes.Black, shape));

        double Along(double x, double y)
        {
            var (sx, sy) = (brush.StartPoint.Point.X * shape, brush.StartPoint.Point.Y);
            var (dx, dy) = (brush.EndPoint.Point.X * shape - sx, brush.EndPoint.Point.Y - sy);
            return ((x * shape - sx) * dx + (y - sy) * dy) / (dx * dx + dy * dy);
        }

        Assert.Equal(0.5, Along(1, 0), 6);
        Assert.Equal(0.5, Along(0, 1), 6);
    }

    /// <summary>
    /// Drawn for real on a slide: at each place, how far it is from one colour
    /// to the other is what WPF draws (the gradient of a square, stretched).
    /// </summary>
    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(45)]
    [InlineData(90)]
    [InlineData(135)]
    [InlineData(200)]
    public void A_gradient_has_the_same_colour_at_each_place_as_in_windows(double angle)
    {
        const int width = 320, height = 180;
        var window = new Window
        {
            Width = width,
            Height = height,
            WindowDecorations = WindowDecorations.None,
            Content = new Border { Background = BackgroundBrush.Of(new BackgroundFill("#000000", "#FFFFFF", angle)) },
        };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        using var frame = window.CaptureRenderedFrame()!;
        using var pixels = frame.Lock();
        var radians = angle * Math.PI / 180;

        foreach (var (x, y) in new[] { (2, 2), (317, 2), (2, 177), (317, 177), (160, 90), (80, 45), (240, 45), (80, 135) })
        {
            var along = 0.5 + ((x + 0.5) / width - 0.5) * Math.Cos(radians) + ((y + 0.5) / height - 0.5) * Math.Sin(radians);
            var expected = 255 * Math.Clamp(along, 0, 1);
            var drawn = Marshal.ReadByte(pixels.Address, y * pixels.RowBytes + x * 4 + 1);
            Assert.True(Math.Abs(expected - drawn) <= 3, $"En {x},{y}: {drawn} en lugar de {expected:0}");
        }

        window.Close();
    }
}
