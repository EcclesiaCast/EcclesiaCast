using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Remote;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// What goes out at the general address of the stream (/salida), as ticked in
/// «Salida para OBS o vMix». Kept in memory because the stream asks for it on
/// every poll; read once at start and written when a box changes.
/// </summary>
public static class GeneralOutputSettings
{
    public static GeneralOutput Current { get; private set; } = GeneralOutput.Everything;

    public static void Load(ISettingsStore settings) => Current = GeneralOutput.Load(settings);

    /// <summary>Applies and saves; OBS picks it up on its next poll.</summary>
    public static void Set(GeneralOutput general, ISettingsStore settings)
    {
        general.Save(settings);
        Current = general;
    }
}
