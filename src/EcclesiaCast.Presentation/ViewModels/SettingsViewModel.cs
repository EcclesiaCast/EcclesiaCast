using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// What «Ajustes» needs beyond the main view model, which holds every
/// preference: which sections and buttons this system has, the texts that
/// name it and the language of the program. The window is bound to
/// <see cref="Main"/> for everything else.
/// </summary>
public sealed class SettingsViewModel(MainViewModel main, IPlatformInfo platform, ISettingsStore settings)
{
    public MainViewModel Main { get; } = main;

    private bool IsMac => platform.System == PlatformSystem.Mac;

    /// <summary>The «Seguir la canción» section.</summary>
    public bool ShowFollowSong => platform.IsAvailable(Feature.FollowSong) && Main.IsListeningAvailable;

    /// <summary>
    /// «Buscar actualizaciones»: where the program cannot update itself, the
    /// section keeps only the count of use and the name of the church.
    /// </summary>
    public bool ShowUpdateCheck => platform.IsAvailable(Feature.Updates);

    /// <summary>The name of that section: its pill and its title.</summary>
    public string UpdatesTitle => ShowUpdateCheck ? Textos.Actualizar_Aviso_Titulo : Textos.Ajustes_Actualizaciones_Contador;

    public string SoundText => SystemTexts.RestartSound(platform.System);

    /// <summary>«Pantalla LED»: what to do with a wider screen names where the resolution is set.</summary>
    public string LedVerticalText => IsMac ? Textos.Ajustes_Led_VerticalMac : Textos.Ajustes_Led_Vertical;

    /// <summary>What the «Atajos» section says about which keys can be given.</summary>
    public string ShortcutsText => IsMac ? Strings.Textos.Ajustes_Atajos_ExplicacionMac : Strings.Textos.Ajustes_Atajos_Explicacion;

    /// <summary>«Color de fondo…» of the new videos.</summary>
    public void PickNewVideoColor(IColorPicker colors)
    {
        if (colors.Pick(Main.NewVideoFitColor) is { } picked)
            Main.NewVideoFitColor = picked;
    }

    // ── Idioma del programa ──────────────────────────────────────

    /// <summary>The languages of the list, each one named in itself.</summary>
    public IReadOnlyList<UiLanguageOption> Languages => UiLanguage.Offered;

    /// <summary>
    /// The language in the list: the one chosen for the next opening, or the
    /// one the program is in. Choosing one saves it; the program changes the
    /// next time it opens, never in the middle of a service.
    /// </summary>
    public UiLanguageOption Language
    {
        get
        {
            var code = UiLanguage.Choose(settings.Get(UiLanguage.SettingKey), System.Globalization.CultureInfo.GetCultureInfo(UiLanguage.Current));
            return Languages.FirstOrDefault(l => l.Code == code) ?? Languages[0];
        }
        set => settings.Set(UiLanguage.SettingKey, value.Code);
    }

    /// <summary>True when the chosen language is not the one the program opened in.</summary>
    public bool LanguageWaitsForRestart => Language.Code != UiLanguage.Current;
}
