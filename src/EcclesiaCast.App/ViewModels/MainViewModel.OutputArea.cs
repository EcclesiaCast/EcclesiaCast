using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Displays;

namespace EcclesiaCast.App.ViewModels;

/// <summary>
/// Ajustes → Pantallas → «Pantalla LED» (pedido del 13/12/2026): an LED
/// controller gets 1920×1080 from the PC and shows only a rectangle of it
/// (the church's is 1152×768). Here the operator says how big that rectangle
/// is and where it starts, and puts the test pattern up to check it.
/// </summary>
public sealed partial class MainViewModel
{
    /// <summary>The area belongs to a real screen: not to the floating window nor to «only the stream».</summary>
    public bool IsOutputAreaAvailable => SelectedDisplay is { Floating: false, BroadcastOnly: false };

    private DisplayInfo? AreaDisplay => IsOutputAreaAvailable ? SelectedDisplay!.Info : null;

    /// <summary>What is saved for the selected screen, kept inside it (the whole screen when nothing is).</summary>
    private OutputArea CurrentArea => AreaDisplay is { } d
        ? (OutputAreaSettings.Saved(d) ?? new OutputArea(0, 0, d.Width, d.Height)).FitIn(d.Width, d.Height)
        : default;

    /// <summary>«La imagen ocupa sólo una parte de esta salida».</summary>
    public bool IsOutputAreaOn
    {
        get => AreaDisplay is { } d && OutputAreaSettings.Saved(d) is not null;
        set
        {
            if (AreaDisplay is not { } d || value == IsOutputAreaOn)
                return;

            // Switched on, it starts as the whole screen: nothing changes on the
            // screen until a size is written.
            OutputAreaSettings.Set(d, value ? CurrentArea : null);
            NotifyOutputArea();
        }
    }

    public int OutputAreaWidth
    {
        get => CurrentArea.Width;
        set => ChangeArea(CurrentArea with { Width = value });
    }

    public int OutputAreaHeight
    {
        get => CurrentArea.Height;
        set => ChangeArea(CurrentArea with { Height = value });
    }

    /// <summary>Pixels from the left of the output where the area starts.</summary>
    public int OutputAreaX
    {
        get => CurrentArea.X;
        set => ChangeArea(CurrentArea with { X = value });
    }

    /// <summary>Pixels from the top of the output where the area starts.</summary>
    public int OutputAreaY
    {
        get => CurrentArea.Y;
        set => ChangeArea(CurrentArea with { Y = value });
    }

    /// <summary>What the numbers mean, in words, under the fields.</summary>
    public string OutputAreaSummary
    {
        get
        {
            if (AreaDisplay is not { } d)
                return "Elegí una pantalla (no «En una ventana» ni «Sólo la transmisión») para usar esto.";

            var a = CurrentArea;
            var where = a.X == 0 && a.Y == 0 ? "desde la esquina de arriba a la izquierda" : $"empezando en X {a.X}, Y {a.Y}";
            return a.IsWhole(d.Width, d.Height)
                ? $"La salida mide {d.Width}×{d.Height} y la imagen la ocupa entera. Escribí el tamaño de la pantalla LED."
                : $"La salida mide {d.Width}×{d.Height}. La imagen va en {a.Width}×{a.Height} ({OutputArea.RatioText(a.Width, a.Height)}), {where}; el resto queda negro.";
        }
    }

    private void ChangeArea(OutputArea wanted)
    {
        if (AreaDisplay is not { } d)
            return;

        // Kept inside the screen: a size too big, or a place that pushes it
        // off, comes back as the closest that fits (and the fields show it).
        OutputAreaSettings.Set(d, wanted.FitIn(d.Width, d.Height));
        NotifyOutputArea();
    }

    private void NotifyOutputArea()
    {
        OnPropertyChanged(nameof(IsOutputAreaOn));
        OnPropertyChanged(nameof(OutputAreaWidth));
        OnPropertyChanged(nameof(OutputAreaHeight));
        OnPropertyChanged(nameof(OutputAreaX));
        OnPropertyChanged(nameof(OutputAreaY));
        OnPropertyChanged(nameof(OutputAreaSummary));
    }

    // ── Patrón de prueba ─────────────────────────────────────────

    /// <summary>The output was off when the pattern came up: it goes off again with it.</summary>
    private bool _patternTurnedOutputOn;

    /// <summary>The test pattern is on the output.</summary>
    public bool IsTestPatternShown
    {
        get => OutputAreaSettings.IsTestPatternShown;
        set
        {
            if (value == IsTestPatternShown)
                return;

            if (value)
            {
                if (AreaDisplay is null)
                    return;

                OutputAreaSettings.ShowTestPattern(true);
                if (!IsProjecting)
                {
                    _patternTurnedOutputOn = EnsureOutputOn();
                    StatusText = "Patrón de prueba en la pantalla.";
                }
            }
            else
            {
                OutputAreaSettings.ShowTestPattern(false);
                if (_patternTurnedOutputOn && IsProjecting)
                    HideOutput();
                _patternTurnedOutputOn = false;
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(TestPatternButtonText));
        }
    }

    public string TestPatternButtonText =>
        IsTestPatternShown ? "Sacar el patrón de prueba" : "Mostrar el patrón de prueba en la pantalla";
}
