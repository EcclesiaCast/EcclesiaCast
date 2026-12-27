using System.Globalization;
using System.Text;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Remote;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Stage;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Data.Persistence;

namespace EcclesiaCast.Presentation.Strings;

/// <summary>What the program brings with a name of its own.</summary>
public enum FactoryKind
{
    NamePlate,
    Countdown,
    Theme,
    SermonDesign,
    Broadcast,
    Transition,
    Stage,
    MediaTab,
}

/// <summary>
/// The names the program comes with, in its language, only to be shown: what is
/// saved, compared, searched and renamed is still the Spanish one. A name the
/// user wrote or changed is not one of these and is shown as it is.
/// </summary>
public static class FactoryNames
{
    private static readonly Dictionary<FactoryKind, HashSet<string>> Names = new()
    {
        [FactoryKind.NamePlate] = [.. NamePlateStyle.Presets.Select(s => s.Name)],
        [FactoryKind.Countdown] = [.. CountdownStyle.Presets.Select(s => s.Name)],
        [FactoryKind.Theme] = [.. ThemePresets.All.Select(p => p.Name), ThemeSeeder.SongThemeName, ThemeSeeder.BibleThemeName],
        [FactoryKind.SermonDesign] = [.. SermonDesigns.Known.Select(d => d.Name)],
        [FactoryKind.Broadcast] = [.. BroadcastPresets.All.Select(p => p.Name)],
        [FactoryKind.Transition] = [.. BroadcastTransitionPresets.All.Select(p => p.Name)],
        [FactoryKind.Stage] = [StageLayoutStore.SingersName, StageLayoutStore.PreacherName, StageLayoutStore.MirrorName],
        [FactoryKind.MediaTab] = [.. MediaTabNames.Starting, MediaExpiry.ArchiveTab, BundledBackgrounds.Tab, BackgroundPack.Tab],
    };

    private static readonly Dictionary<FactoryKind, Dictionary<string, string>> Descriptions = new()
    {
        [FactoryKind.Theme] = ThemePresets.All.ToDictionary(p => p.Description, p => p.Name),
        [FactoryKind.SermonDesign] = SermonDesigns.Known.ToDictionary(d => d.Description, d => d.Name),
        [FactoryKind.Broadcast] = BroadcastPresets.All.ToDictionary(p => p.Description, p => p.Name),
        [FactoryKind.Transition] = BroadcastTransitionPresets.All.ToDictionary(p => p.Description, p => p.Name),
    };

    /// <summary>The names of a kind, as they are saved.</summary>
    public static IReadOnlyCollection<string> Of(FactoryKind kind) => Names[kind];

    public static string Name(FactoryKind kind, string name) =>
        name is not null && Names[kind].Contains(name) ? TextLookup.Get(Key(kind, name)) : name!;

    /// <summary>A media tab, in a message: the ones the program starts with are said in its language.</summary>
    public static string Tab(string tab) => Name(FactoryKind.MediaTab, tab);

    /// <summary>The tab a name shown or typed stands for: one of <paramref name="tabs"/> as it is, or the saved name of the one shown so.</summary>
    public static string SavedTab(string? shown, IEnumerable<string> tabs)
    {
        var typed = shown?.Trim() ?? string.Empty;
        return tabs.Contains(typed, StringComparer.OrdinalIgnoreCase)
            ? typed
            : Names[FactoryKind.MediaTab].FirstOrDefault(tab => string.Equals(Tab(tab), typed, StringComparison.OrdinalIgnoreCase)) ?? typed;
    }

    /// <summary>The name of a card of the gallery of looks, which says what kind it is.</summary>
    public static string Look(LookChoice look) => OfLook(look, Name, look.Name);

    public static string LookDescription(LookChoice look) => OfLook(look, Description, look.Description);

    private static string OfLook(LookChoice look, Func<FactoryKind, string, string> show, string text) => look.Kind switch
    {
        LookKind.Design => show(FactoryKind.SermonDesign, text),
        LookKind.Preset or LookKind.SharedTheme or LookKind.AsItIs => show(FactoryKind.Theme, text),
        _ => text,
    };

    /// <summary>The description that goes with a name of the program; any other text stays.</summary>
    public static string Description(FactoryKind kind, string description) =>
        description is not null && Descriptions.TryGetValue(kind, out var known) && known.TryGetValue(description, out var name)
            ? TextLookup.Get(Key(kind, name) + ".Descripcion")
            : description!;

    /// <summary>«Foto y degradé» → «Fabrica.NamePlate.FotoYDegrade».</summary>
    private static string Key(FactoryKind kind, string name)
    {
        var key = new StringBuilder("Fabrica.").Append(kind).Append('.');
        var startsWord = true;
        foreach (var c in name.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                continue;
            if (!char.IsAsciiLetterOrDigit(c))
            {
                startsWord = true;
                continue;
            }

            key.Append(startsWord ? char.ToUpperInvariant(c) : c);
            startsWord = false;
        }

        return key.ToString();
    }
}
