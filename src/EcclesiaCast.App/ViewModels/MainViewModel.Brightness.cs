using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Media;

namespace EcclesiaCast.App.ViewModels;

/// <summary>
/// «Brillo» (tanda O de la 1.6.1): darker or lighter media, so the text stands
/// out. Unlike the blur, which each media keeps for itself, it belongs to the
/// tab: every media of «Fondos» comes out equally dark, say. It is kept in the
/// rule of the tab and drawn as a veil over the media and under the text.
/// </summary>
public sealed partial class MainViewModel
{
    /// <summary>Brightness of the media on screen, −100 (darker) to +100 (lighter): the one of its tab.</summary>
    [ObservableProperty]
    private double _backgroundBrightness;

    /// <summary>Set while the dial follows the screen, so following it never writes the rule.</summary>
    private bool _syncingBrightness;

    /// <summary>
    /// The tab of the media on screen, as the library has it; null for what
    /// does not come from a tab (a logo, a live web page or window, nothing).
    /// </summary>
    private string? BrightnessTab
    {
        get
        {
            if (_presentation.Background is not { Id: > 0 } background)
                return null;
            var tab = _allMedia.FirstOrDefault(m => m.Id == background.Id)?.Category ?? background.Category;
            return string.IsNullOrWhiteSpace(tab) ? null : tab;
        }
    }

    /// <summary>Puts on the dial and the screen the brightness of the tab of the media on screen.</summary>
    /// <summary>The media on screen comes from a tab, so «Brillo» has somewhere to be kept.</summary>
    [ObservableProperty]
    private bool _canSetBrightness;

    private void SyncBackgroundBrightness()
    {
        var tab = BrightnessTab;
        CanSetBrightness = tab is not null;
        var brightness = tab is not null ? TabRule(tab).Brightness : 0;
        _syncingBrightness = true;
        try
        {
            BackgroundBrightness = brightness;
        }
        finally
        {
            _syncingBrightness = false;
        }

        Projection.BackgroundBrightness = brightness;
    }

    partial void OnBackgroundBrightnessChanged(double value)
    {
        var amount = MediaTabRule.ClampBrightness((int)Math.Round(value));
        Projection.BackgroundBrightness = amount;
        if (_syncingBrightness || BrightnessTab is not { } tab)
            return;

        var rule = TabRule(tab);
        if (rule.Brightness == amount)
            return;

        SaveMediaTabRule(tab, rule with { Brightness = amount });
        StatusText = amount == 0
            ? $"«{tab}»: sus medios se ven como son."
            : $"«{tab}»: brillo {amount:+0;−0} para todos sus medios (queda guardado en la pestaña).";
    }

    [RelayCommand]
    private void ClearBrightness() => BackgroundBrightness = 0;

    /// <summary>
    /// The picture the cards of the grid show behind the words
    /// (<see cref="SlideCardBackdrop"/>): the song's own background, or the
    /// Bible's. Null when they show the theme's.
    /// </summary>
    private MediaItem? SlideCardMedia =>
        SlideCardBackdrop is null ? null
        : IsSongOpen ? OwnBackgroundOf(SelectedSong)
        : IsBibleOpen ? BibleBackgroundMedia
        : null;

    /// <summary>Its brightness: the one of its tab plus its own.</summary>
    public double SlideCardBrightness =>
        SlideCardMedia is { } media ? MediaColour.Brightness(TabRule(media.Category).Brightness, media) : 0;

    /// <summary>Its tint, its opacity already in the brush; null without one.</summary>
    public System.Windows.Media.Brush? SlideCardTint
    {
        get
        {
            var media = SlideCardMedia;
            if (BrightnessVeil.TintBrush(media?.Tint) is not { } solid || MediaColour.TintOpacity(media) <= 0)
                return null;

            var brush = new System.Windows.Media.SolidColorBrush(solid.Color) { Opacity = MediaColour.TintOpacity(media) };
            brush.Freeze();
            return brush;
        }
    }

    private void RefreshSlideCardBrightness()
    {
        OnPropertyChanged(nameof(SlideCardBrightness));
        OnPropertyChanged(nameof(SlideCardTint));
    }

    /// <summary>The cards follow their picture: whenever it may have changed, so may its brightness.</summary>
    protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName == nameof(SlideCardBackdrop))
            RefreshSlideCardBrightness();
    }
}
