using System.Windows;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.App.Services;

/// <summary>
/// The canvas one output is drawn on, with its shape. Each output has its own
/// (tanda T de pantallas, pedido del 15/12/2026): the screen, LIVE, PREVIEW
/// and the slide cards follow <see cref="Main"/> (the LED area of Ajustes →
/// Pantallas, the shape of the floating window, or the whole monitor); the
/// stage screen follows <see cref="Stage"/> (its own monitor and its own area);
/// the stream follows <see cref="Broadcast"/> (16:9 or 9:16, chosen in
/// «Salida para OBS o vMix…»). Before, there was a single one and the stage
/// mirror copied the shape of the LED. The designers keep the 1920×1080 of
/// the designs.
/// </summary>
public sealed class OutputCanvas
{
    /// <summary>The projector or LED screen: what LIVE, PREVIEW and the cards copy.</summary>
    public static OutputCanvas Main { get; } = new();

    /// <summary>The stage screen, with the shape of its own monitor (or its own area).</summary>
    public static OutputCanvas Stage { get; } = new();

    /// <summary>The stream (the pages for OBS): horizontal 16:9 or vertical 9:16.</summary>
    public static OutputCanvas Broadcast { get; } = new();

    public OutputCanvas()
        : this(SlideCanvas.Design)
    {
    }

    /// <summary>A canvas that keeps one shape (a box of the stage screen).</summary>
    public OutputCanvas(SlideCanvas canvas) => Current = canvas;

    /// <summary>The canvas everything that copies this output is drawn on.</summary>
    public SlideCanvas Current { get; private set; }

    /// <summary>Raised on the UI thread when the shape of this output changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Takes the shape of the output (width over height).</summary>
    public void SetRatio(double ratio)
    {
        var canvas = SlideCanvas.ForRatio(ratio);
        if (canvas == Current)
            return;

        Current = canvas;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Keeps <paramref name="element"/> at the size of the canvas while it is
    /// on screen. Subscribed only while loaded, so a closed window is not kept
    /// alive by this event.
    /// </summary>
    public void SizeToCanvas(FrameworkElement element)
    {
        void Apply()
        {
            element.Width = Current.Width;
            element.Height = Current.Height;
        }

        void OnChanged(object? sender, EventArgs e) => Apply();

        Apply();
        element.Loaded += (_, _) =>
        {
            Changed -= OnChanged;
            Changed += OnChanged;
            Apply();
        };
        element.Unloaded += (_, _) => Changed -= OnChanged;
    }
}
