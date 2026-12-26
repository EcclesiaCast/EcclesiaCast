using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Styling;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// A glowing frame around one element of a window that a tutorial step opened
/// (the lyrics box of the song editor, the QR of the phone window): the tour's
/// own overlay only covers the main window, so the other windows get this.
/// </summary>
public sealed class TourPulse
{
    private readonly AdornerLayer _layer;
    private readonly Border _frame;
    private readonly CancellationTokenSource _beating = new();

    private TourPulse(AdornerLayer layer, Border frame)
    {
        _layer = layer;
        _frame = frame;
    }

    /// <summary>The element framed, for the tests.</summary>
    internal Visual? Target => AdornerLayer.GetAdornedElement(_frame);

    /// <summary>Frames <paramref name="element"/>; null if its window has no adorner layer yet.</summary>
    public static TourPulse? Show(Control element)
    {
        var layer = AdornerLayer.GetAdornerLayer(element);
        if (layer is null)
            return null;

        var accent = element.TryFindResource("AccentSoftBrush", out var found) && found is IBrush brush
            ? brush
            : Brushes.DeepSkyBlue;
        // 4 around the element, with a line of 3 centred on that edge.
        var frame = new Border
        {
            BorderBrush = accent,
            BorderThickness = new Thickness(3),
            CornerRadius = new CornerRadius(7.5),
            Margin = new Thickness(-5.5),
            IsHitTestVisible = false,
        };
        AdornerLayer.SetAdornedElement(frame, element);
        AdornerLayer.SetIsClipEnabled(frame, false);
        layer.Children.Add(frame);

        var pulse = new TourPulse(layer, frame);
        var beat = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(700),
            IterationCount = IterationCount.Infinite,
            PlaybackDirection = PlaybackDirection.Alternate,
            Children =
            {
                new KeyFrame { Cue = new Cue(0), Setters = { new Setter(Visual.OpacityProperty, 1.0) } },
                new KeyFrame { Cue = new Cue(1), Setters = { new Setter(Visual.OpacityProperty, 0.45) } },
            },
        };
        _ = Fades.Watched(beat.RunAsync(frame, pulse._beating.Token), "el marco del tutorial");
        return pulse;
    }

    public void Remove()
    {
        _beating.Cancel();
        _layer.Children.Remove(_frame);
    }
}
