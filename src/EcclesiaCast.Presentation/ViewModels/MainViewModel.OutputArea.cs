using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// Ajustes → Pantallas → «Pantalla LED» (pedido del 13/12/2026): an LED
/// controller gets 1920×1080 from the PC and shows only a rectangle of it
/// (the church's is 1152×768). Here the operator says how big that rectangle
/// is and where it starts, and puts the test pattern up to check it.
/// Tanda T (15/12/2026): the main output and the stage screen each have their
/// own area and their own shape, and the place can be picked from a list
/// («Arriba a la izquierda», «En el medio»…) instead of counting pixels.
/// </summary>
public sealed partial class MainViewModel
{
    // ── Qué pantalla se ajusta ───────────────────────────────────

    /// <summary>0 = the main output (projector or LED), 1 = the stage screen.</summary>
    private int _areaTarget;

    /// <summary>The fields of «Pantalla LED» are for the stage screen, not the main output.</summary>
    private bool AreaTargetIsStage => _areaTarget == 1 && SelectedStageDisplay is not null;

    /// <summary>The names of the two outputs that can have an area, for the list above the fields.</summary>
    public IReadOnlyList<string> OutputAreaTargets { get; } =
    [
        Textos.Area_LaSalidaDeLaLista,
        Textos.Area_ElEscenario,
    ];

    /// <summary>Which output the fields are for. Changing it takes the test pattern away.</summary>
    public int OutputAreaTarget
    {
        get => AreaTargetIsStage ? 1 : 0;
        set
        {
            var target = value == 1 && SelectedStageDisplay is not null ? 1 : 0;
            if (target == OutputAreaTarget && target == _areaTarget)
                return;

            IsTestPatternShown = false;
            _areaTarget = target;
            _chosenAnchor = -1;
            NotifyOutputArea();
        }
    }

    /// <summary>There is a stage screen chosen: the list of what to adjust is shown.</summary>
    public bool CanChooseAreaTarget => SelectedStageDisplay is not null;

    partial void OnSelectedStageDisplayChanged(DisplayOption? value)
    {
        // Chosen, not picked by the program (MainViewModel.DisplayGuard).
        if (!_refreshingDisplays)
            _stageGuessed = false;

        if (value is null && _areaTarget == 1)
        {
            IsTestPatternShown = false;
            _areaTarget = 0;
        }

        SyncStageCanvas();
        OnPropertyChanged(nameof(CanChooseAreaTarget));
        NotifyOutputArea();
    }

    // ── La forma del escenario ───────────────────────────────────

    /// <summary>
    /// Width over height of the stage screen: its own area, or its whole
    /// monitor; 16:9 while none is chosen. Never the shape of the LED (pedido
    /// del 15/12/2026, punto 27 de la prueba).
    /// </summary>
    public double StageAspectRatio => SelectedStageDisplay?.Info is { } info
        ? OutputAreaSettings.For(info)?.Ratio ?? AspectFit.RatioOf(info.Width, info.Height)
        : AspectFit.DefaultRatio;

    private void SyncStageCanvas()
    {
        OutputCanvas.Stage.SetRatio(StageAspectRatio);
        OnPropertyChanged(nameof(StageAspectRatio));
    }

    // ── El área ──────────────────────────────────────────────────

    /// <summary>The area belongs to a real screen: not to the floating window nor to «only the stream».</summary>
    public bool IsOutputAreaAvailable => AreaDisplay is not null;

    private DisplayInfo? AreaDisplay => AreaTargetIsStage
        ? SelectedStageDisplay!.Info
        : SelectedDisplay is { Floating: false, BroadcastOnly: false } ? SelectedDisplay.Info : null;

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
        set => ChangeSize(CurrentArea with { Width = value });
    }

    public int OutputAreaHeight
    {
        get => CurrentArea.Height;
        set => ChangeSize(CurrentArea with { Height = value });
    }

    /// <summary>Pixels from the left of the output where the area starts.</summary>
    public int OutputAreaX
    {
        get => CurrentArea.X;
        set
        {
            _chosenAnchor = -1;
            ChangeArea(CurrentArea with { X = value });
        }
    }

    /// <summary>Pixels from the top of the output where the area starts.</summary>
    public int OutputAreaY
    {
        get => CurrentArea.Y;
        set
        {
            _chosenAnchor = -1;
            ChangeArea(CurrentArea with { Y = value });
        }
    }

    // ── Punto de partida (punto 14 de la prueba) ─────────────────

    /// <summary>The place picked in the list, kept while its numbers still match (−1: none).</summary>
    private int _chosenAnchor = -1;

    /// <summary>
    /// Where the area goes, in words: the nine places of the list, and a last
    /// one for numbers written by hand that match none of them.
    /// </summary>
    public IReadOnlyList<string> OutputAreaAnchors { get; } =
    [
        Textos.Area_Lugar_ArribaIzquierda,
        Textos.Area_Lugar_ArribaCentro,
        Textos.Area_Lugar_ArribaDerecha,
        Textos.Area_Lugar_MedioIzquierda,
        Textos.Area_Lugar_Medio,
        Textos.Area_Lugar_MedioDerecha,
        Textos.Area_Lugar_AbajoIzquierda,
        Textos.Area_Lugar_AbajoCentro,
        Textos.Area_Lugar_AbajoDerecha,
        Textos.Area_Lugar_Otro,
    ];

    private const int AnchorByHand = 9;

    /// <summary>
    /// The place of the list the area is in. Picking one works out «Desde la
    /// izquierda» and «Desde arriba»; a size changed afterwards keeps the
    /// area in that place (centred stays centred).
    /// </summary>
    public int OutputAreaAnchor
    {
        get => AreaDisplay is { } d ? AnchorOf(CurrentArea, d) : 0;
        set
        {
            if (AreaDisplay is not { } d || value is < 0 or >= AnchorByHand)
                return;

            _chosenAnchor = value;
            ChangeArea(OutputAreaPlacement.Place(CurrentArea, value, d.Width, d.Height));
        }
    }

    private int AnchorOf(OutputArea area, DisplayInfo d)
    {
        if (_chosenAnchor >= 0 && OutputAreaPlacement.Place(area, _chosenAnchor, d.Width, d.Height) == area)
            return _chosenAnchor;

        return OutputAreaPlacement.AnchorOf(area, d.Width, d.Height) ?? AnchorByHand;
    }

    /// <summary>A new size: the area stays in the place of the list it was in.</summary>
    private void ChangeSize(OutputArea wanted)
    {
        if (AreaDisplay is not { } d)
            return;

        var anchor = AnchorOf(CurrentArea, d);
        var area = wanted.FitIn(d.Width, d.Height);
        if (anchor != AnchorByHand)
        {
            _chosenAnchor = anchor;
            area = OutputAreaPlacement.Place(area, anchor, d.Width, d.Height);
        }

        ChangeArea(area);
    }

    /// <summary>What the numbers mean, in words, under the fields.</summary>
    public string OutputAreaSummary
    {
        get
        {
            if (AreaDisplay is not { } d)
                return Textos.Area_ElegiUnaPantalla;

            var a = CurrentArea;
            var anchor = AnchorOf(a, d);
            var where = anchor == AnchorByHand
                ? string.Format(Textos.Area_EmpezandoEn, a.X, a.Y)
                : OutputAreaAnchors[anchor].ToLowerInvariant();
            var output = AreaTargetIsStage ? Textos.Area_ElEscenario : Textos.Area_LaSalida;
            return a.IsWhole(d.Width, d.Height)
                ? string.Format(Textos.Area_Entera, output, d.Width, d.Height)
                : string.Format(Textos.Area_Parte, output, d.Width, d.Height,
                    a.Width, a.Height, OutputArea.RatioText(a.Width, a.Height), where);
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
        OnPropertyChanged(nameof(OutputAreaTarget));
        OnPropertyChanged(nameof(IsOutputAreaAvailable));
        OnPropertyChanged(nameof(IsOutputAreaOn));
        OnPropertyChanged(nameof(OutputAreaWidth));
        OnPropertyChanged(nameof(OutputAreaHeight));
        OnPropertyChanged(nameof(OutputAreaX));
        OnPropertyChanged(nameof(OutputAreaY));
        OnPropertyChanged(nameof(OutputAreaAnchor));
        OnPropertyChanged(nameof(OutputAreaSummary));
    }

    // ── Patrón de prueba ─────────────────────────────────────────

    /// <summary>The output was off when the pattern came up: it goes off again with it.</summary>
    private bool _patternTurnedOutputOn;

    /// <summary>The stage screen was closed when the pattern came up on it: it closes again with it.</summary>
    private bool _patternOpenedStage;

    /// <summary>
    /// The operator sent something to the output, or turned it on: taking the
    /// pattern away no longer turns it off. Only for the interface that asks
    /// for it (<c>IOperatorScreen.GuardsTheChoice</c>, the Avalonia program):
    /// WPF still turns it off (docs/pendientes.md).
    /// </summary>
    private void OutputIsNoLongerThePatterns()
    {
        if (_operatorScreen.GuardsTheChoice)
            _patternTurnedOutputOn = false;
    }

    /// <summary>The same for the stage screen, when the operator opens it.</summary>
    private void StageIsNoLongerThePatterns()
    {
        if (_operatorScreen.GuardsTheChoice)
            _patternOpenedStage = false;
    }

    /// <summary>The test pattern is on the output whose fields are shown.</summary>
    public bool IsTestPatternShown
    {
        get => OutputAreaSettings.IsTestPatternShown;
        set
        {
            if (value == IsTestPatternShown)
                return;

            if (value)
            {
                if (AreaDisplay is not { } d)
                    return;

                if (AreaTargetIsStage)
                {
                    if (!_stage.IsVisible)
                    {
                        if (_operatorScreen.Holds(d) || d.DeviceName == SelectedDisplay?.Info.DeviceName)
                        {
                            StatusText = Textos.Area_PrendeElEscenario;
                            return;
                        }

                        _stage.ShowOn(d, ActiveStageLayout);
                        _patternOpenedStage = true;
                    }

                    OutputAreaSettings.ShowTestPattern(d);
                    StatusText = Textos.Area_PatronEnElEscenario;
                }
                else
                {
                    OutputAreaSettings.ShowTestPattern(d);
                    if (!IsProjecting)
                    {
                        _patternTurnedOutputOn = EnsureOutputOn();
                        StatusText = Textos.Area_PatronEnLaPantalla;
                    }
                }
            }
            else
            {
                OutputAreaSettings.ShowTestPattern(null);
                if (_patternTurnedOutputOn && IsProjecting)
                    HideOutput();
                if (_patternOpenedStage && _stage.IsVisible)
                    _stage.Hide();
                _patternTurnedOutputOn = false;
                _patternOpenedStage = false;
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(TestPatternButtonText));
        }
    }

    public string TestPatternButtonText =>
        IsTestPatternShown ? Textos.Area_SacarPatron : Textos.Area_MostrarPatron;
}
