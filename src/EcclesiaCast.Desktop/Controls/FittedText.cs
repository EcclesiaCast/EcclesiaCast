using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The text of a slide card, made smaller until it fits in the card (WPF's
/// TextFit; the steps are <see cref="CardTextFit"/>'s). It holds one
/// <see cref="TextBlock"/> and gives it its size.
/// </summary>
public sealed class FittedText : Decorator
{
    public static readonly StyledProperty<double> MaxFontSizeProperty =
        AvaloniaProperty.Register<FittedText, double>(nameof(MaxFontSize), 12d);

    static FittedText() => AffectsMeasure<FittedText>(MaxFontSizeProperty);

    /// <summary>The size the text has when it fits as it is.</summary>
    public double MaxFontSize { get => GetValue(MaxFontSizeProperty); set => SetValue(MaxFontSizeProperty, value); }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Child is TextBlock { Text: { Length: > 0 } text } block
            && double.IsFinite(availableSize.Width) && double.IsFinite(availableSize.Height)
            && availableSize.Width > 0 && availableSize.Height > 0)
        {
            var typeface = new Typeface(block.FontFamily, block.FontStyle, block.FontWeight);
            var size = CardTextFit.Size(MaxFontSize, availableSize.Height, tried =>
            {
                // Measured apart, so trying sizes does not set the block's again and again.
                using var layout = new TextLayout(text, typeface, tried, Brushes.White,
                    textWrapping: TextWrapping.Wrap, maxWidth: availableSize.Width);
                return layout.Height;
            });

            if (block.FontSize != size)
                block.FontSize = size;
        }

        return base.MeasureOverride(availableSize);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        // A new text may fit at another size.
        if (change.Property == ChildProperty)
        {
            if (change.OldValue is TextBlock old)
                old.PropertyChanged -= OnTextChanged;
            if (change.NewValue is TextBlock block)
                block.PropertyChanged += OnTextChanged;
        }
    }

    private void OnTextChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == TextBlock.TextProperty)
            InvalidateMeasure();
    }
}
