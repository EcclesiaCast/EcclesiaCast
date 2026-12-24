using System.Windows;

namespace EcclesiaCast.App.Controls;

/// <summary>Keeps an element at the size of the canvas of an output (<see cref="OutputCanvas"/>).</summary>
public static class CanvasSizing
{
    /// <summary>
    /// Keeps <paramref name="element"/> at the size of the canvas while it is
    /// on screen. Subscribed only while loaded, so a closed window is not kept
    /// alive by this event.
    /// </summary>
    public static void SizeToCanvas(this OutputCanvas canvas, FrameworkElement element)
    {
        void Apply()
        {
            element.Width = canvas.Current.Width;
            element.Height = canvas.Current.Height;
        }

        void OnChanged(object? sender, EventArgs e) => Apply();

        Apply();
        element.Loaded += (_, _) =>
        {
            canvas.Changed -= OnChanged;
            canvas.Changed += OnChanged;
            Apply();
        };
        element.Unloaded += (_, _) => canvas.Changed -= OnChanged;
    }
}
