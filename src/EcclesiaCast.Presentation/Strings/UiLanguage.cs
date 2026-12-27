using EcclesiaCast.Core.Localization;
using System.Globalization;
using System.Runtime.CompilerServices;
using EcclesiaCast.Core.Abstractions;
using Serilog;

namespace EcclesiaCast.Presentation.Strings;

/// <summary>A language the program can be in, named in that same language.</summary>
public sealed record UiLanguageOption(string Code, string Name);

/// <summary>
/// The language of the program: of its menus, buttons and messages, never of
/// what is projected (docs/plan-idiomas.md, section 3). It is chosen once, as
/// the program opens: changing it in «Ajustes» waits for the next opening.
/// Only the language of the texts changes (CurrentUICulture); dates and
/// numbers keep following the system.
/// </summary>
public static class UiLanguage
{
    /// <summary>The language saved in «Ajustes»; none until the operator picks one.</summary>
    public const string SettingKey = "ui.language";

    /// <summary>The base language: every text exists in it.</summary>
    public const string Spanish = "es";

    /// <summary>The formats Windows asks for, kept to go back to them in Spanish.</summary>
    private static CultureInfo _systemFormats = CultureInfo.CurrentCulture;


    /// <summary>
    /// The pseudo-language (accents and 30 % longer), for the tests that look
    /// for cut or forgotten texts. It is never offered in «Ajustes».
    /// </summary>
    public const string Pseudo = "qps-ploc";

    /// <summary>What «Ajustes» offers, each one in its own language.</summary>
    public static IReadOnlyList<UiLanguageOption> Offered { get; } =
    [
        new(Spanish, "Español"), // no se traduce
        new("pt-BR", "Português (Brasil)"), // no se traduce
        new("en", "English"), // no se traduce
        new("it", "Italiano"), // no se traduce
    ];

    /// <summary>The language the program opened in.</summary>
    public static string Current { get; private set; } = Spanish;

    /// <summary>
    /// The language of the program: the one saved if it is one of ours; if
    /// not, the system's (any Portuguese is Brazil's); if not, Spanish.
    /// </summary>
    public static string Choose(string? saved, CultureInfo system)
    {
        if (saved == Pseudo || Offered.Any(o => o.Code == saved))
            return saved!;

        for (var culture = system; !string.IsNullOrEmpty(culture.Name); culture = culture.Parent)
        {
            if (Offered.FirstOrDefault(o => string.Equals(o.Code, culture.Name, StringComparison.OrdinalIgnoreCase)) is { } exact)
                return exact.Code;
        }

        return Offered.FirstOrDefault(o => o.Code.Split('-')[0] == system.TwoLetterISOLanguageName)?.Code ?? Spanish;
    }

    /// <summary>
    /// As the program opens, before the first window or view model is made:
    /// reads the choice and puts the program in that language.
    /// </summary>
    public static string ApplyAtStart(ISettingsStore settings)
    {
        var system = CultureInfo.CurrentUICulture;
        var code = Choose(settings.Get(SettingKey), system);
        Apply(code);
        Log.Information("Idioma del programa: {Language} (el del sistema es {System})", code, system.Name);
        return code;
    }

    /// <summary>Puts the texts in <paramref name="code"/>. Tests use it and put Spanish back.</summary>
    public static void Apply(string code)
    {
        var culture = CultureInfo.GetCultureInfo(code);
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentUICulture = culture;
        Textos.Culture = culture;
        Current = code;

        // Dates and numbers follow the chosen language; in Spanish they stay
        // as Windows writes them, which is how the program always showed them.
        var other = code is Spanish or Pseudo ? null : culture;
        Say.Formats = other;
        CultureInfo.DefaultThreadCurrentCulture = other;
        CultureInfo.CurrentCulture = other ?? _systemFormats;
    }

    /// <summary>
    /// Until the program chooses, the texts are Spanish, whatever the
    /// computer's language: so the tests read the same texts on any machine.
    /// </summary>
#pragma warning disable CA2255 // The texts of this assembly need a language before anything reads them.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void StartInSpanish()
    {
        _systemFormats = CultureInfo.CurrentCulture;
        Textos.Culture = CultureInfo.GetCultureInfo(Spanish);
        CoreMessages.Install();
    }
}
