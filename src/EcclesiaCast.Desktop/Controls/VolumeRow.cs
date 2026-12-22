using Avalonia;
using Avalonia.Controls;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The row of the volume under LIVE, as WPF's <c>VolumeRow_SizeChanged</c>
/// (prueba.13, 11/12): on a small screen the row did not fit and the bar of
/// the volume vanished; the «100 %» is shown only if, with it, the bar keeps
/// at least <see cref="SliderComfortWidth"/> of width.
/// </summary>
internal static class VolumeRow
{
    public const double SliderComfortWidth = 80;

    /// <summary>On the grid of the row: its first child is the 🔊/🔇 button, its text the percent.</summary>
    public static readonly AttachedProperty<bool> HidesPercentProperty =
        AvaloniaProperty.RegisterAttached<Grid, bool>("HidesPercent", typeof(VolumeRow));

    static VolumeRow()
    {
        HidesPercentProperty.Changed.AddClassHandler<Grid>((row, e) =>
        {
            row.SizeChanged -= OnSizeChanged;
            if (e.NewValue is true)
                row.SizeChanged += OnSizeChanged;
        });
    }

    public static bool GetHidesPercent(Grid row) => row.GetValue(HidesPercentProperty);

    public static void SetHidesPercent(Grid row, bool value) => row.SetValue(HidesPercentProperty, value);

    /// <summary>Whether the percent fits beside a bar of <see cref="SliderComfortWidth"/> (WPF's sum).</summary>
    public static bool PercentFits(double rowWidth, double buttonWidth) =>
        // The 🔊/🔇 button, the bar's margin, the bar, and the percent (34 at least + 6 of margin).
        rowWidth >= buttonWidth + 6 + SliderComfortWidth + 40;

    private static void OnSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (sender is not Grid row || row.Children.OfType<TextBlock>().FirstOrDefault() is not { } percent)
            return;

        var button = row.Children.OfType<Control>().FirstOrDefault()?.Bounds.Width ?? 30;
        var show = PercentFits(e.NewSize.Width, button);
        if (percent.IsVisible != show)
            percent.IsVisible = show;
    }
}
