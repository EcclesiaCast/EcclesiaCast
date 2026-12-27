using System.Collections;
using System.Globalization;
using EcclesiaCast.Core.Localization;

namespace EcclesiaCast.Presentation.Strings;

/// <summary>
/// The translator of <see cref="Say"/>: a message of Core is found among the
/// texts by its Spanish words and said in the language of the program. The
/// descriptions that come with the program are found the same way.
/// </summary>
public static class CoreMessages
{
    private static readonly Lazy<Dictionary<string, string>> KeyOfSpanish = new(Index);

    public static void Install() => Say.Translator = Translate;

    private static string? Translate(string spanish) =>
        KeyOfSpanish.Value.TryGetValue(spanish, out var key) ? TextLookup.Get(key) : null;

    private static Dictionary<string, string> Index()
    {
        var index = new Dictionary<string, string>(StringComparer.Ordinal);
        // The manager keeps this set for itself: it is read, never closed.
        var texts = Textos.ResourceManager.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: false)!;
        foreach (DictionaryEntry entry in (IEnumerable)texts)
        {
            var key = (string)entry.Key;
            if (key.StartsWith("Nucleo.", StringComparison.Ordinal)
                || key.StartsWith("Fabrica.Stage.", StringComparison.Ordinal)
                || key.StartsWith("Fabrica.MediaTab.", StringComparison.Ordinal)
                || (key.StartsWith("Fabrica.", StringComparison.Ordinal) && key.EndsWith(".Descripcion", StringComparison.Ordinal)))
                index.TryAdd((string)entry.Value!, key);
        }

        return index;
    }
}
