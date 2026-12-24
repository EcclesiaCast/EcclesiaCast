using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Presentation.Services;

/// <summary>The saved QR codes, in one place for the main window and the sermon editor.</summary>
public static class SavedQrSettings
{
    public static SavedQrs? Current { get; private set; }

    public static void Load(ISettingsStore settings) => Current = new SavedQrs(settings);
}
