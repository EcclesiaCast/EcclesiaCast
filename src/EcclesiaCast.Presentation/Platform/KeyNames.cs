using System.Text.RegularExpressions;

namespace EcclesiaCast.Presentation.Platform;

/// <summary>
/// The one place that says what each key is called on each system. The
/// program's texts are written once, as Windows says them («Ctrl+K», «Supr»,
/// «F3»), and this turns a text into what a Mac keyboard has (⌘K, ⌘ + borrar,
/// ⌘G). On Windows it gives back the very same text, untouched.
/// </summary>
/// <remarks>
/// It is a table of phrases first (a key that means two things, like F3 —
/// Logo on the output, «next» in the lyrics search — is told apart by the
/// words around it) and a few exact key names after. Nothing else is looked
/// for, so a text without a key name comes back as it went in.
/// </remarks>
public static class KeyNames
{
    /// <summary>
    /// Phrases that change as a whole, before any key name is looked at. A
    /// longer one goes before a shorter one that it contains.
    /// </summary>
    private static readonly (string Windows, string Mac)[] Phrases =
    [
        // F3 of the lyrics search is ⌘G on a Mac (without fn, F3 opens Mission Control).
        ("↓ o F3 la siguiente · ↑ la anterior", "↓ o ⌘G la siguiente · ↑ o ⌘⇧G la anterior"),

        // The windows that are not on a Mac: PowerPoint is not brought in.
        ("imágenes, videos, PDF o PowerPoint", "imágenes, videos o PDF"),
        ("imágenes, videos, PDF y PowerPoint", "imágenes, videos y PDF"),
        ("Imágenes, videos, PDF y PowerPoint", "Imágenes, videos y PDF"),
        ("un PDF o un PowerPoint", "un PDF"),
        ("un PDF o PowerPoint", "un PDF"),

        // The file browser.
        ("desde el Explorador", "desde el Finder"),
        ("del Explorador", "del Finder"),
        ("el Explorador", "el Finder"),

        // Nobody calls a Mac «la PC» (batch 23).
        ("Modo PC de bajo rendimiento", "Modo de bajo rendimiento"),
        ("modo PC de bajo rendimiento", "modo de bajo rendimiento"),
        ("el nombre de la PC", "el nombre de la Mac"),
        ("al reiniciar la PC", "al reiniciar la Mac"),
        ("en otra PC de la red", "en otra computadora de la red"),
        ("esta PC", "esta Mac"),
        // The window of the addresses for OBS (batch 28z).
        ("esta misma PC", "esta misma Mac"), // no se traduce: regla sobre el español
        ("En otra PC", "En otra computadora"), // no se traduce: regla sobre el español
        ("desde otra PC", "desde otra computadora"), // no se traduce: regla sobre el español
        ("la otra PC no encuentra", "la otra computadora no encuentra"), // no se traduce: regla sobre el español
        ("Trabaja más la PC", "Trabaja más la Mac"), // no se traduce: regla sobre el español
    ];

    /// <summary>
    /// Key names, looked for exactly. The order matters: the long ones first
    /// («Ctrl+Enter» before «Ctrl+» and a letter).
    /// </summary>
    private static readonly (Regex Windows, string Mac)[] Names =
    [
        (new(@"Ctrl \+ rueda", RegexOptions.CultureInvariant), "⌘ + rueda"),
        (new(@"Ctrl\+clic", RegexOptions.CultureInvariant), "⌘+clic"),
        (new(@"Ctrl\+Enter", RegexOptions.CultureInvariant), "⌘+Enter"),

        // Redo is ⇧⌘Z on a Mac (⌘Y keeps working there too).
        (new(@"Ctrl\+Y(?![A-Za-z])", RegexOptions.CultureInvariant), "⌘⇧Z"),
        (new(@"Ctrl\+([A-Z])(?![A-Za-z])", RegexOptions.CultureInvariant), "⌘$1"),

        // A Mac keyboard has no Supr key: the big «borrar» removes with ⌘ (fn + borrar too).
        (new(@"\bSuprimir\b", RegexOptions.CultureInvariant), "⌘ + borrar"),
        (new(@"\bSupr\b", RegexOptions.CultureInvariant), "⌘ + borrar"),

        // F1 to F4 of the output are ⌘1 to ⌘4 (without fn they are brightness and Mission Control).
        (new(@"\bF([1-4])\b", RegexOptions.CultureInvariant), "⌘$1"),
    ];

    /// <summary>The text of a Windows keyboard turned into the one of <paramref name="system"/>.</summary>
    public static string Text(PlatformSystem system, string windowsText)
    {
        ArgumentNullException.ThrowIfNull(windowsText);
        if (system != PlatformSystem.Mac)
            return windowsText;

        var text = windowsText;
        foreach (var (windows, mac) in Phrases)
            text = text.Replace(windows, mac, StringComparison.Ordinal);
        foreach (var (windows, mac) in Names)
            text = windows.Replace(text, mac);
        return text;
    }
}
