using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Displays;

namespace EcclesiaCast.App.Services;

/// <summary>
/// Ajustes → Pantallas → «Pantalla LED»: the part of each output where the
/// picture goes, and the test pattern that helps to set it. Shared by the
/// settings (which change them) and the output window (which draws them).
/// </summary>
public static class OutputAreaSettings
{
    private static ISettingsStore? s_settings;

    /// <summary>Raised on the UI thread when an area changes, or the test pattern comes on or off.</summary>
    public static event EventHandler? Changed;

    /// <summary>The test pattern is on the output instead of the picture.</summary>
    public static bool IsTestPatternShown { get; private set; }

    public static void Load(ISettingsStore settings)
    {
        s_settings = settings;
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>The area saved for this output, kept inside it; null when the picture fills it all.</summary>
    public static OutputArea? For(DisplayInfo display)
    {
        if (FloatingOutput.IsFloating(display) || BroadcastOnlyOutput.IsBroadcastOnly(display))
            return null;

        if (OutputArea.Parse(s_settings?.Get(OutputArea.SettingKey(display.DeviceName))) is not { } saved)
            return null;

        var area = saved.FitIn(display.Width, display.Height);
        return area.IsWhole(display.Width, display.Height) ? null : area;
    }

    /// <summary>The area saved for this output as it was written, or null.</summary>
    public static OutputArea? Saved(DisplayInfo display) =>
        OutputArea.Parse(s_settings?.Get(OutputArea.SettingKey(display.DeviceName)));

    /// <summary>Saves (or, with null, takes away) the area of an output.</summary>
    public static void Set(DisplayInfo display, OutputArea? area)
    {
        s_settings?.Set(OutputArea.SettingKey(display.DeviceName), area?.ToSetting() ?? string.Empty);
        Changed?.Invoke(null, EventArgs.Empty);
    }

    public static void ShowTestPattern(bool show)
    {
        if (IsTestPatternShown == show)
            return;

        IsTestPatternShown = show;
        Changed?.Invoke(null, EventArgs.Empty);
    }
}
