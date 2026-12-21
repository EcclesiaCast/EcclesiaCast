using Avalonia;
using Avalonia.Controls;
using EcclesiaCast.Core.Displays;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// Holds a picture at the proportion of the screen, the Avalonia side of the
/// WPF <c>AspectFitBox</c>: as wide as the panel allows up to the width that
/// makes it <see cref="MaxBoxHeight"/> tall, and centred.
/// </summary>
public sealed class AspectFitBox : Decorator
{
    public static readonly StyledProperty<double> AspectRatioProperty =
        AvaloniaProperty.Register<AspectFitBox, double>(nameof(AspectRatio), AspectFit.DefaultRatio);

    public static readonly StyledProperty<double> MaxBoxHeightProperty =
        AvaloniaProperty.Register<AspectFitBox, double>(nameof(MaxBoxHeight), 165d);

    public static readonly StyledProperty<bool> FitsHeightProperty =
        AvaloniaProperty.Register<AspectFitBox, bool>(nameof(FitsHeight));

    static AspectFitBox()
    {
        AffectsMeasure<AspectFitBox>(AspectRatioProperty, MaxBoxHeightProperty, FitsHeightProperty);
        AffectsArrange<AspectFitBox>(AspectRatioProperty, MaxBoxHeightProperty, FitsHeightProperty);
    }

    /// <summary>
    /// When the panel hands over a height (a window the operator sized), that
    /// height is the limit instead of <see cref="MaxBoxHeight"/>, and the box
    /// sits centred in it. With no height to fit it behaves as always (the
    /// same property of the WPF box; the Multivista uses it).
    /// </summary>
    public bool FitsHeight { get => GetValue(FitsHeightProperty); set => SetValue(FitsHeightProperty, value); }

    private double Limit(double available) =>
        FitsHeight && !double.IsInfinity(available) && available > 0 ? available : MaxBoxHeight;

    /// <summary>Width over height of the output screen.</summary>
    public double AspectRatio { get => GetValue(AspectRatioProperty); set => SetValue(AspectRatioProperty, value); }

    /// <summary>The height the box never goes beyond.</summary>
    public double MaxBoxHeight { get => GetValue(MaxBoxHeightProperty); set => SetValue(MaxBoxHeightProperty, value); }

    protected override Size MeasureOverride(Size availableSize)
    {
        var (width, height) = AspectFit.Compute(availableSize.Width, Limit(availableSize.Height), AspectRatio);
        Child?.Measure(new Size(width, height));

        // Takes the whole width the panel offers, so the box can be centred in it.
        return new Size(double.IsInfinity(availableSize.Width) ? width : availableSize.Width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var (width, height) = AspectFit.Compute(finalSize.Width, Limit(finalSize.Height), AspectRatio);
        var top = FitsHeight ? Math.Max(0, (finalSize.Height - height) / 2) : 0;
        Child?.Arrange(new Rect((finalSize.Width - width) / 2, top, width, height));
        return finalSize;
    }
}
