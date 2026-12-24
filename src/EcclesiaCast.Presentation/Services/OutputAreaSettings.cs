using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Displays;

namespace EcclesiaCast.Presentation.Services;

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

    /// <summary>The test pattern is on an output instead of the picture.</summary>
    public static bool IsTestPatternShown => TestPatternDevice is not null;

    /// <summary>The Windows name of the output the test pattern is on (the main one or the stage), or null.</summary>
    public static string? TestPatternDevice { get; private set; }

    /// <summary>The test pattern goes on this output.</summary>
    public static bool ShowsTestPatternOn(DisplayInfo? display) =>
        display is not null && TestPatternDevice == display.DeviceName;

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

    /// <summary>Puts the test pattern on <paramref name="display"/>, or (with null) takes it away.</summary>
    public static void ShowTestPattern(DisplayInfo? display)
    {
        var device = display?.DeviceName;
        if (TestPatternDevice == device)
            return;

        TestPatternDevice = device;
        Changed?.Invoke(null, EventArgs.Empty);
    }
}
