using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The sermon designs of the church's own (tanda M), in one place for the
/// main window, the sermon design editor and the gallery, which renames and
/// deletes them.
/// </summary>
public static class OwnSermonDesignSettings
{
    public static OwnSermonDesigns? Current { get; private set; }

    public static void Load(ISettingsStore settings) => Current = new OwnSermonDesigns(settings);

    /// <summary>The designs saved; none before the settings are loaded.</summary>
    public static IReadOnlyList<SermonDesign> All => Current?.All ?? [];
}
