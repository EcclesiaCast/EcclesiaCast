using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Remote;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The transitions of the stream («Transmisión → Estilos de la transmisión… →
/// Transiciones»), in one place for the window that sets them and the server
/// that tells OBS.
/// </summary>
public static class BroadcastTransitionSettings
{
    public static BroadcastTransitions Current { get; private set; } = BroadcastTransitions.Default;

    public static void Load(ISettingsStore settings) =>
        Current = BroadcastTransitions.Parse(settings.Get(BroadcastTransitions.SettingKey));

    /// <summary>Applies and saves them; OBS picks them up on its next poll.</summary>
    public static void Set(BroadcastTransitions value, ISettingsStore settings)
    {
        Current = value.Clamp();
        settings.Set(BroadcastTransitions.SettingKey, Current.ToSetting());
    }
}
