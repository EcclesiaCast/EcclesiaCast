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

    static AspectFitBox()
    {
        AffectsMeasure<AspectFitBox>(AspectRatioProperty, MaxBoxHeightProperty);
        AffectsArrange<AspectFitBox>(AspectRatioProperty, MaxBoxHeightProperty);
    }

    /// <summary>Width over height of the output screen.</summary>
    public double AspectRatio { get => GetValue(AspectRatioProperty); set => SetValue(AspectRatioProperty, value); }

    /// <summary>The height the box never goes beyond.</summary>
    public double MaxBoxHeight { get => GetValue(MaxBoxHeightProperty); set => SetValue(MaxBoxHeightProperty, value); }

    protected override Size MeasureOverride(Size availableSize)
    {
        var (width, height) = AspectFit.Compute(availableSize.Width, MaxBoxHeight, AspectRatio);
        Child?.Measure(new Size(width, height));

        // Takes the whole width the panel offers, so the box can be centred in it.
        return new Size(double.IsInfinity(availableSize.Width) ? width : availableSize.Width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var (width, height) = AspectFit.Compute(finalSize.Width, MaxBoxHeight, AspectRatio);
        Child?.Arrange(new Rect((finalSize.Width - width) / 2, 0, width, height));
        return finalSize;
    }
}
