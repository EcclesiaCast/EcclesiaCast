using System.Windows;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Remote;

namespace EcclesiaCast.App.Views;

/// <summary>
/// «Transmisión → Transiciones de la transmisión…»: how the words come in on
/// OBS or vMix, and how long each kind of thing takes.
/// </summary>
public partial class BroadcastTransitionsWindow : Window
{
    private readonly ISettingsStore _settings;

    public BroadcastTransitionsWindow(ISettingsStore settings)
    {
        InitializeComponent();
        _settings = settings;
        Fill(BroadcastTransitionSettings.Current);
    }

    private void Fill(BroadcastTransitions values)
    {
        // The items of the list are in the order of the enum.
        EffectBox.SelectedIndex = (int)values.TextEffect;
        TextField.SetSilently(values.TextSeconds);
        MediaField.SetSilently(values.MediaSeconds);
        OverlayField.SetSilently(values.OverlaySeconds);
    }

    private void Defaults_Click(object sender, RoutedEventArgs e) => Fill(BroadcastTransitions.Default);

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        BroadcastTransitionSettings.Set(
            new BroadcastTransitions(
                (BroadcastTextEffect)EffectBox.SelectedIndex, TextField.Value, MediaField.Value, OverlayField.Value),
            _settings);
        DialogResult = true;
    }
}
