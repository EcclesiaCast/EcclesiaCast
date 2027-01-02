using System.Windows;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.App.Services;

/// <summary>
/// The canvas of the projection, with the shape of the output (tanda 2 de
/// pantallas LED): the LED area of Ajustes → Pantallas, the shape of the
/// floating window, or the whole monitor. The main window keeps it up to date
/// (<c>MainViewModel.OutputAspectRatio</c>); the screen, LIVE, PREVIEW, the
/// stage mirror and the slide cards draw on it. The designers keep the
/// 1920×1080 of the designs, and the stream (OBS) stays 16:9: its page sizes
/// everything in parts of its own screen.
/// </summary>
public static class OutputCanvas
{
    /// <summary>The canvas everything that copies the output is drawn on.</summary>
    public static SlideCanvas Current { get; private set; } = SlideCanvas.Design;

    /// <summary>Raised on the UI thread when the shape of the output changes.</summary>
    public static event EventHandler? Changed;

    /// <summary>Takes the shape of the output (width over height).</summary>
    public static void SetRatio(double ratio)
    {
        var canvas = SlideCanvas.ForRatio(ratio);
        if (canvas == Current)
            return;

        Current = canvas;
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>
    /// Keeps <paramref name="element"/> at the size of the canvas while it is
    /// on screen. Subscribed only while loaded, so a closed window is not kept
    /// alive by this static event.
    /// </summary>
    public static void SizeToCanvas(FrameworkElement element)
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
