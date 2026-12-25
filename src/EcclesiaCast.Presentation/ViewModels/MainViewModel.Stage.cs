using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Diagnostics;
using EcclesiaCast.Core.Displays;
using EcclesiaCast.Core.Logos;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Performance;
using EcclesiaCast.Core.Playlists;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Stage;
using EcclesiaCast.Core.Timing;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Data.Persistence;
using Serilog;

namespace EcclesiaCast.Presentation.ViewModels;

public sealed partial class MainViewModel
{
    // ── Pantalla de escenario ────────────────────────────────────

    private const string StageDisplayKey = "stage.display";

    /// <summary>Displays offered for the stage screen, plus a "no usar" entry.</summary>
    public ObservableCollection<DisplayOption> StageDisplays { get; } = [];

    [ObservableProperty]
    private DisplayOption? _selectedStageDisplay;

    [ObservableProperty]
    private bool _isStageVisible;

    private readonly IStageDesigner _stageDesigner;

    private List<StageLayout> _stageLayouts = [];

    /// <summary>The saved arrangements of the stage screen, in the order they are offered.</summary>
    public IReadOnlyList<StageLayout> StageLayouts => _stageLayouts;

    /// <summary>
    /// The arrangement the stage screen (and its copy in the preview) is
    /// showing. The view redraws when this changes, so edits always replace
    /// the object instead of changing it in place.
    /// </summary>
    [ObservableProperty]
    private StageLayout _activeStageLayout = new();

    private void LoadStageLayouts()
    {
        var state = StageLayoutStore.Load(_settings);
        _stageLayouts = [.. state.Layouts];
        ActiveStageLayout = state.Active;
        OnPropertyChanged(nameof(StageLayouts));
    }

    /// <summary>Quick switch from the ▾ next to the stage button: takes effect on the open screen at once.</summary>
    [RelayCommand]
    private void SelectStageLayout(StageLayout? layout)
    {
        if (layout is null || ReferenceEquals(layout, ActiveStageLayout))
            return;

        ActiveStageLayout = layout;
        StageLayoutStore.Save(_settings, _stageLayouts, layout.Name);
        _stage.ApplyLayout(layout);
        StatusText = $"Escenario: {layout.Name}.";
    }

    /// <summary>Opens the editor; what it returns replaces the saved arrangements.</summary>
    [RelayCommand]
    private void EditStage()
    {
        var result = _stageDesigner.Edit(_stageLayouts, ActiveStageLayout.Name);
        if (result is null)
            return;

        _stageLayouts = [.. result.Layouts];
        StageLayoutStore.Save(_settings, _stageLayouts, result.ActiveName);
        OnPropertyChanged(nameof(StageLayouts));

        // A new object even when nothing about the active one changed: the
        // views compare by reference and must redraw after an edit.
        ActiveStageLayout = result.Active.Clone();
        _stageLayouts[_stageLayouts.FindIndex(l => l.Name == result.Active.Name)] = ActiveStageLayout;
        _stage.ApplyLayout(ActiveStageLayout);
        StatusText = "Escenarios guardados.";
    }

    private const string PreviewShowsStageKey = "layout.preview.stage";

    /// <summary>
    /// What the PREVIEW panel shows: the next slide (false) or the stage
    /// screen as the band sees it (true). Remembered between services.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewIsStage), nameof(PreviewIsNext), nameof(SplitPreviewMode))]
    private bool _previewShowsStage;

    partial void OnPreviewShowsStageChanged(bool value) =>
        _settings.Set(PreviewShowsStageKey, value ? "1" : "0");

    private const string PreviewShowsBroadcastKey = "layout.preview.broadcast";

    /// <summary>
    /// With the boxes split, the PREVIEW box shows the stream (the page OBS
    /// loads) instead of the next slide or the stage. Wins over
    /// <see cref="PreviewShowsStage"/>. Remembered between services.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewIsStage), nameof(PreviewIsBroadcast), nameof(PreviewIsNext), nameof(SplitPreviewMode))]
    private bool _previewShowsBroadcast;

    partial void OnPreviewShowsBroadcastChanged(bool value)
    {
        _settings.Set(PreviewShowsBroadcastKey, value ? "1" : "0");
        UpdateBroadcastPreview();
    }

    /// <summary>
    /// The interface can show the stream inside the window. False where it has
    /// no browser (the Avalonia program on a Mac): what was chosen on a
    /// computer that can stays remembered, and the box shows what it has.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewIsStage), nameof(PreviewIsBroadcast), nameof(PreviewIsNext), nameof(SplitPreviewMode),
        nameof(MultiviewTitle), nameof(MultiviewMenuText), nameof(MultiviewMenuHint), nameof(MultiviewButtonHint))]
    private bool _hasBroadcastView = true;

    partial void OnHasBroadcastViewChanged(bool value) => UpdateBroadcastPreview();

    // The Multivista names what it shows: two views without a browser.
    public string MultiviewTitle => HasBroadcastView ? Textos.Multivista_ConTransmision_Titulo : Textos.Multivista_Titulo;

    public string MultiviewMenuText => HasBroadcastView ? Textos.Menu_Ver_Multivista_ConTransmision : Textos.Menu_Ver_Multivista;

    public string MultiviewMenuHint =>
        HasBroadcastView ? Textos.Menu_Ver_Multivista_ConTransmisionAyuda : Textos.Menu_Ver_MultivistaAyuda;

    public string MultiviewButtonHint =>
        HasBroadcastView ? Textos.Multivista_ConTransmision_BotonAyuda : Textos.Multivista_Boton_Ayuda;

    /// <summary>What the split PREVIEW box shows: 0 = Siguiente, 1 = Escenario, 2 = Transmisión.</summary>
    public int SplitPreviewMode
    {
        get => HasBroadcastView && PreviewShowsBroadcast ? 2 : PreviewShowsStage ? 1 : 0;
        set
        {
            PreviewShowsBroadcast = value == 2;
            if (value != 2)
                PreviewShowsStage = value == 1;
            OnPropertyChanged();
        }
    }

    // ── LIVE, PREVIEW and stage in one box ──
    // The operator window can show the three as tabs of a single box (the
    // default) or as two boxes. Whether it is merged is a layout choice that
    // MainWindow keeps and remembers; it hands it over here so the XAML can
    // bind to what each box has to show.

    /// <summary>LIVE, PREVIEW and the stage view are tabs of one box.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOutputSplit), nameof(ShowLivePanel), nameof(ShowPreviewPanel),
        nameof(PreviewIsStage), nameof(PreviewIsBroadcast), nameof(PreviewIsNext), nameof(ShowTransportInPreview))]
    private bool _isOutputMerged = true;

    /// <summary>The tab on show while merged: 0 = LIVE, 1 = PREVIEW, 2 = ESCENARIO, 3 = TRANSMISIÓN.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowLivePanel), nameof(ShowPreviewPanel), nameof(PreviewIsStage),
        nameof(PreviewIsBroadcast), nameof(PreviewIsNext))]
    private int _mergedTab;

    partial void OnMergedTabChanged(int value) => UpdateBroadcastPreview();

    partial void OnIsOutputMergedChanged(bool value) => UpdateBroadcastPreview();

    public bool IsOutputSplit => !IsOutputMerged;

    /// <summary>The LIVE box is on show: always when split, only on its own tab when merged.</summary>
    public bool ShowLivePanel => !IsOutputMerged || MergedTab == 0;

    public bool ShowPreviewPanel => !IsOutputMerged || MergedTab != 0;

    /// <summary>
    /// The PREVIEW box shows the stage screen instead of the next slide: the
    /// ESCENARIO tab when merged, the Siguiente / Escenario toggle when split.
    /// </summary>
    public bool PreviewIsStage => IsOutputMerged ? MergedTab == 2 : PreviewShowsStage && !PreviewIsBroadcast;

    /// <summary>
    /// The PREVIEW box shows the stream as OBS sees it (the page of
    /// «/salida»): the TRANSMISIÓN tab when merged, the Transmisión toggle when split.
    /// </summary>
    public bool PreviewIsBroadcast => HasBroadcastView && (IsOutputMerged ? MergedTab == 3 : PreviewShowsBroadcast);

    /// <summary>The PREVIEW box shows the slide that comes next.</summary>
    public bool PreviewIsNext => !PreviewIsStage && !PreviewIsBroadcast;

    /// <summary>
    /// The address the TRANSMISIÓN view loads: the page with everything, as
    /// OBS loads it. Null while the view is not on show, so the page stops
    /// asking the server (three times a second) and its videos stop.
    /// </summary>
    [ObservableProperty]
    private string? _broadcastPreviewAddress;

    /// <summary>
    /// Points the TRANSMISIÓN view at the stream, or away from it. Showing it
    /// turns the server on if it was off and leaves it on, as «Salida para OBS
    /// o vMix…» does: without it there is no page to show.
    /// </summary>
    private void UpdateBroadcastPreview()
    {
        // The Multivista window (tanda 10) shows the same page, with its own view.
        var inBox = ShowPreviewPanel && PreviewIsBroadcast;
        var inMultiview = IsMultiviewOpen && HasBroadcastView;
        if (!inBox && !inMultiview)
        {
            BroadcastPreviewAddress = null;
            MultiviewBroadcastAddress = null;
            return;
        }

        if (!StartRemote())
        {
            BroadcastPreviewAddress = null;
            MultiviewBroadcastAddress = null;
            Notice.Show(Textos.Remoto_PuertosOcupados, Textos.Remoto_SinPuertoParaVer, NoticeKind.Warning);
            return;
        }

        // «localhost»: the same address OBS on this computer uses.
        BroadcastPreviewAddress = inBox ? _remote!.BroadcastAddress : null;
        MultiviewBroadcastAddress = inMultiview ? _remote!.BroadcastAddress : null;
    }

    /// <summary>
    /// The video controls follow the video, not the LIVE tab: with the box
    /// merged, someone looking at PREVIEW still needs to pause what is playing.
    /// Like under LIVE they stay in place, greyed out with no video, so the box
    /// keeps its size when switching tabs (tanda Q de la 1.6.1).
    /// </summary>
    public bool ShowTransportInPreview => IsOutputMerged;

    /// <summary>
    /// Turns the stage display on or off. It must not land on the same screen
    /// as the congregation's output — that would replace the projection with
    /// the musicians' view.
    /// </summary>
    [RelayCommand]
    private void ToggleStage()
    {
        if (IsStageVisible)
        {
            _stage.Hide();
            StatusText = "Pantalla de escenario apagada.";
            return;
        }

        if (SelectedStageDisplay is null)
        {
            StatusText = "Elegí en qué pantalla va el escenario.";
            return;
        }

        ShowStageOn(SelectedStageDisplay);
    }

    /// <summary>
    /// Puts the stage on a screen, after the checks: never the congregation's
    /// screen, and a warning before it covers the operator's panel.
    /// </summary>
    /// <param name="turningOn">The operator turned it on (not just moved it to another screen).</param>
    private bool ShowStageOn(DisplayOption display, bool turningOn = true)
    {
        if (display.Info.DeviceName == SelectedDisplay?.Info.DeviceName)
        {
            Notice.Show(
                "La vista de los músicos taparía lo que ve la congregación.\n\n"
                + "Elegí otro monitor para el escenario.",
                "El escenario y la salida no pueden ir en la misma pantalla",
                NoticeKind.Warning);
            return false;
        }

        // With only two screens the stage can only land on the operator's own,
        // covering the panel it was started from. Say so, and say how to get
        // out, before it happens.
        if (_operatorScreen.Holds(display.Info))
        {
            var answer = Notice.Confirm(
                "El escenario va a ocupar esta misma pantalla y va a tapar el panel del operador.\n\n"
                + "Para cerrarlo, hacé doble clic sobre él.",
                "Prender igual", "Cancelar", destructive: true);
            if (!answer)
                return false;
        }

        // Turned on, it is the operator's now: the test pattern does not close it.
        _patternStage.Happens(turningOn ? ScreenEvent.Projected : ScreenEvent.Moved);
        _stage.ShowOn(display.Info, ActiveStageLayout);
        _settings.Set(StageDisplayKey, display.Info.DeviceName);
        RememberMonitor(StageMonitorKey, display.Info);
        StatusText = $"Escenario en {display.Label}.";
        return true;
    }

    /// <summary>
    /// A screen picked by hand (in the ▾ next to 🎭 or in Ajustes) is kept for
    /// next time, and with the stage on it moves there at once; before, it
    /// stayed where it was until it was switched off and on again.
    /// </summary>
    partial void OnSelectedStageDisplayChanged(DisplayOption? oldValue, DisplayOption? newValue)
    {
        // Filling the list again (a screen plugged or unplugged) is not the
        // operator's choice: nothing is kept and nothing moves.
        if (_refreshingDisplays || _revertingStageDisplay
            || newValue is null || newValue.Info.DeviceName == oldValue?.Info.DeviceName)
            return;

        if (!IsStageVisible)
        {
            _settings.Set(StageDisplayKey, newValue.Info.DeviceName);
            RememberMonitor(StageMonitorKey, newValue.Info);
            return;
        }

        // Refused (the congregation's screen, or «Cancelar»): the list goes
        // back to where the stage still is.
        if (!ShowStageOn(newValue, turningOn: false))
            _dispatcher.Post(() =>
            {
                _revertingStageDisplay = true;
                SelectedStageDisplay = oldValue;
                _revertingStageDisplay = false;
            });
    }

    private bool _revertingStageDisplay;

    [RelayCommand]
    private void ResetStageTimer()
    {
        _stage.ResetTimer();
        UpdateTimes();
        StatusText = "Cronómetro del escenario en cero.";
    }
}
