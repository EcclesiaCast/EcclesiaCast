using Serilog;

namespace EcclesiaCast.Presentation.Strings;

/// <summary>
/// A text by its key, as the screens ask for it (<c>{t:T Ajustes.General}</c>).
/// Code uses the properties of <see cref="Textos"/>, which the compiler checks.
/// </summary>
public static class TextLookup
{
    /// <summary>
    /// The text of <paramref name="key"/> in the program's language; the
    /// Spanish one if that language does not have it yet. A key that does not
    /// exist shows itself between ⟦ ⟧, so it is seen on the screen and in the
    /// tests (and it goes to the log).
    /// </summary>
    public static string Get(string key)
    {
        if (Textos.ResourceManager.GetString(key, Textos.Culture) is { } text)
            return text;

        Log.Warning("Falta el texto {Key} en Textos.resx", key);
        return Missing(key);
    }

    /// <summary>How a key without a text is shown.</summary>
    public static string Missing(string key) => "⟦" + key + "⟧";
}
