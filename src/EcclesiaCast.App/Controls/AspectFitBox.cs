using System.Windows;
using System.Windows.Controls;
using EcclesiaCast.Core.Displays;

namespace EcclesiaCast.App.Controls;

/// <summary>
/// Holds the LIVE and PREVIEW pictures at the proportion of the output
/// screen. The box is as wide as the panel allows up to the width that makes it
/// <see cref="MaxBoxHeight"/> tall, and sits centred: widening the panel leaves
/// room at the sides instead of stretching the picture or growing it downward.
/// With <see cref="FitsHeight"/>, a panel given a height of its own (dragged
/// with the dividers) makes the box as tall as that height allows instead.
/// </summary>
public sealed class AspectFitBox : Decorator
{
    public static readonly DependencyProperty AspectRatioProperty =
        DependencyProperty.Register(nameof(AspectRatio), typeof(double), typeof(AspectFitBox),
            new FrameworkPropertyMetadata(AspectFit.DefaultRatio,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

    public static readonly DependencyProperty MaxBoxHeightProperty =
        DependencyProperty.Register(nameof(MaxBoxHeight), typeof(double), typeof(AspectFitBox),
            new FrameworkPropertyMetadata(165d,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

    public static readonly DependencyProperty FitsHeightProperty =
        DependencyProperty.Register(nameof(FitsHeight), typeof(bool), typeof(AspectFitBox),
            new FrameworkPropertyMetadata(false,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>Width over height of the output screen.</summary>
    public double AspectRatio
    {
        get => (double)GetValue(AspectRatioProperty);
        set => SetValue(AspectRatioProperty, value);
    }

    /// <summary>The height the box never goes beyond (unless <see cref="FitsHeight"/> gives it a height).</summary>
    public double MaxBoxHeight
    {
        get => (double)GetValue(MaxBoxHeightProperty);
        set => SetValue(MaxBoxHeightProperty, value);
    }

    /// <summary>
    /// When the panel hands over a height (a row the operator sized), that
    /// height is the limit instead of <see cref="MaxBoxHeight"/>, and the box
    /// sits centred in it. With no height to fit (an automatic row) it behaves
    /// as always.
    /// </summary>
    public bool FitsHeight
    {
        get => (bool)GetValue(FitsHeightProperty);
        set => SetValue(FitsHeightProperty, value);
    }

    private double Limit(double available) =>
        FitsHeight && !double.IsInfinity(available) && available > 0 ? available : MaxBoxHeight;

    protected override Size MeasureOverride(Size constraint)
    {
        var (width, height) = AspectFit.Compute(constraint.Width, Limit(constraint.Height), AspectRatio);
        Child?.Measure(new Size(width, height));

        // Takes the whole width the panel offers, so the box can be centred in it.
        return new Size(double.IsInfinity(constraint.Width) ? width : constraint.Width, height);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var (width, height) = AspectFit.Compute(arrangeSize.Width, Limit(arrangeSize.Height), AspectRatio);
        var top = FitsHeight ? Math.Max(0, (arrangeSize.Height - height) / 2) : 0;
        Child?.Arrange(new Rect((arrangeSize.Width - width) / 2, top, width, height));
        return arrangeSize;
    }
}
