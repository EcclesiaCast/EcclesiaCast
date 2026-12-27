using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Remote;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// The «📡 transmisión» boxes: what goes out on OBS or vMix as an
/// announcement (see <see cref="BroadcastContent"/>).
/// </summary>
public sealed partial class MainViewModel
{
    [ObservableProperty]
    private bool _streamQuickText;

    [ObservableProperty]
    private bool _streamOverlay;

    [ObservableProperty]
    private bool _streamCountdown;

    /// <summary>The box of the folder of media that is open.</summary>
    [ObservableProperty]
    private bool _streamMediaTab;

    /// <summary>
    /// Names of the folders that go out on the stream: the list of folders marks
    /// them. Replaced, never edited, like <see cref="MutedMediaTabs"/>.
    /// </summary>
    [ObservableProperty]
    private HashSet<string> _streamMediaTabs = new(StringComparer.OrdinalIgnoreCase);

    private BroadcastContent StreamContent => new(StreamQuickText, StreamOverlay, StreamCountdown);

    private void LoadBroadcastContent()
    {
        StreamQuickText = _settings.Get(BroadcastContent.QuickTextKey) == "1";
        StreamOverlay = _settings.Get(BroadcastContent.OverlayKey) == "1";
        StreamCountdown = _settings.Get(BroadcastContent.CountdownKey) == "1";
    }

    partial void OnStreamQuickTextChanged(bool value) =>
        SaveStreamBox(BroadcastContent.QuickTextKey, value, Textos.Transmision_Que_TextoRapido);

    partial void OnStreamOverlayChanged(bool value) =>
        SaveStreamBox(BroadcastContent.OverlayKey, value, Textos.Transmision_Que_AvisoAlPie);

    partial void OnStreamCountdownChanged(bool value)
    {
        SaveStreamBox(BroadcastContent.CountdownKey, value, Textos.Transmision_Que_CuentaRegresiva);
        SyncCountdownOutputs();
        // Ticked with a countdown up, it goes out on the stream from now on.
        if (value && _presentation.Countdown is { } countdown)
            _patternOutput.CountdownTouched(countdown.OnScreen, onStream: true);
        UpdateCountdownBar();
    }

    private void SaveStreamBox(string key, bool value, string what)
    {
        // Reading the saved box at start-up is not a change of the operator's.
        if ((_settings.Get(key) == "1") == value)
            return;

        _settings.Set(key, value ? "1" : "0");
        StatusText = string.Format(value ? Textos.Transmision_Que_Sale : Textos.Transmision_Que_NoSale, what);
    }

    private bool IsStreamTab(string? tab) =>
        !string.IsNullOrWhiteSpace(tab) && _settings.Get(BroadcastContent.MediaTabKey(tab)) == "1";

    private void RefreshStreamMediaTabs() =>
        StreamMediaTabs = new HashSet<string>(MediaTabs.Where(IsStreamTab), StringComparer.OrdinalIgnoreCase);

    /// <summary>True when the folder goes out on the stream; its menu asks it to word its entry.</summary>
    public bool IsStreamMediaTab(string? tab) => IsStreamTab(tab);

    private void SetStreamTab(string tab, bool value)
    {
        _settings.Set(BroadcastContent.MediaTabKey(tab), value ? "1" : "0");
        RefreshStreamMediaTabs();
        StatusText = value
            ? string.Format(Textos.Transmision_Pestana_Sale, FactoryNames.Tab(tab))
            : string.Format(Textos.Transmision_Pestana_NoSale, FactoryNames.Tab(tab));
    }

    partial void OnStreamMediaTabChanged(bool value)
    {
        if (!_loadingMediaTab)
            SetStreamTab(SelectedMediaTab, value);
    }

    /// <summary>Right click on a folder → «Sacar en la transmisión» / «No sacar…».</summary>
    [RelayCommand]
    private void ToggleMediaTabStream(string? tab)
    {
        if (string.IsNullOrWhiteSpace(tab))
            return;

        SetStreamTab(tab, !IsStreamTab(tab));
        SyncMediaTabOptions();
    }

    /// <summary>The media on screen is of a folder that goes out on the stream.</summary>
    private bool IsOnAirMediaInStreamTab() =>
        _presentation.Background is { Id: > 0 } onScreen
        && IsStreamTab(_allMedia.FirstOrDefault(m => m.Id == onScreen.Id)?.Category);
}
