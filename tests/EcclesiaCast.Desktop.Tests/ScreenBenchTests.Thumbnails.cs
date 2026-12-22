using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

public sealed partial class ScreenBenchTests
{
    /// <summary>The width of the sample of cards: four of 240 with 6 around each (as in WPF).</summary>
    private const double ThumbnailsWidth = 4 * (240 + 12);

    /// <summary>Batch 28k: the boxes of the stage screen with their frames and fills, at half size (as in WPF).</summary>
    [AvaloniaFact]
    public void The_stage_boxes_with_frames_and_fills_are_drawn()
    {
        var canvas = new Canvas { Width = 1920, Height = 1080, Background = Brushes.Black, ClipToBounds = true };
        foreach (var box in StageFrameSamples.Boxes())
            canvas.Children.Add(new StageBoxView(box, null));

        var size = Draw(new Viewbox { Width = 960, Height = 540, Stretch = Stretch.Uniform, Child = canvas },
            "escenario-marcos", 960);
        Assert.Equal(960, size.Width);
    }

    /// <summary>
    /// Batch 28k: one card of each kind, with the same slides, the same picture
    /// and the same brightness as the WPF bench (ThumbnailSamples).
    /// </summary>
    [AvaloniaFact]
    public void The_cards_of_the_grid_are_drawn()
    {
        var bitmap = new WriteableBitmap(
            new PixelSize(ThumbnailSamples.PictureWidth, ThumbnailSamples.PictureHeight),
            new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        using (var pixels = bitmap.Lock())
            System.Runtime.InteropServices.Marshal.Copy(ThumbnailSamples.Picture(), 0, pixels.Address,
                ThumbnailSamples.PictureWidth * ThumbnailSamples.PictureHeight * 4);

        var panel = new WrapPanel { Background = new SolidColorBrush(Color.Parse("#14161C")) };
        foreach (var sample in ThumbnailSamples.Cards())
        {
            panel.Children.Add(new Border
            {
                Width = 240,
                Height = 135,
                Margin = new Thickness(6),
                CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(Color.Parse("#10141E")),
                BorderBrush = new SolidColorBrush(Color.Parse("#2A2E3A")),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(1),
                Child = new SlideThumbnail
                {
                    Slide = sample.Slide,
                    Backdrop = sample.OwnPicture ? bitmap : null,
                    BackdropBrightness = sample.Brightness,
                },
            });
        }

        var size = Draw(panel, "diapositivas-miniaturas", ThumbnailsWidth);
        Assert.Equal((int)ThumbnailsWidth, size.Width);
    }
}
