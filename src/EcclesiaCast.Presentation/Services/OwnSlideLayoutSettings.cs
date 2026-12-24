using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Presentation.Services;

/// <summary>The slide arrangements of the church's own, for the slide editor.</summary>
public static class OwnSlideLayoutSettings
{
    public static OwnSlideLayouts? Current { get; private set; }

    public static void Load(ISettingsStore settings) => Current = new OwnSlideLayouts(settings);
}
