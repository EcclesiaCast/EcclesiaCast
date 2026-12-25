using Avalonia.Controls;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>Keeps a control at the size of the canvas of an output (<see cref="OutputCanvas"/>), as WPF's <c>CanvasSizing</c>.</summary>
internal static class CanvasSizing
{
    /// <summary>
    /// Keeps <paramref name="control"/> at the size of the canvas while it is on
    /// screen. It listens only while attached, so a closed window is not kept
    /// alive by this event.
    /// </summary>
    public static void SizeToCanvas(this OutputCanvas canvas, Control control)
    {
        void Apply()
        {
            control.Width = canvas.Current.Width;
            control.Height = canvas.Current.Height;
        }

        void OnChanged(object? sender, EventArgs e) => Apply();

        Apply();
        control.AttachedToVisualTree += (_, _) =>
        {
            canvas.Changed -= OnChanged;
            canvas.Changed += OnChanged;
            Apply();
        };
        control.DetachedFromVisualTree += (_, _) => canvas.Changed -= OnChanged;
    }
}
