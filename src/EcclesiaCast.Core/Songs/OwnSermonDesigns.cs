using System.Text.Json;
using EcclesiaCast.Core.Abstractions;

namespace EcclesiaCast.Core.Songs;

/// <summary>
/// The sermon designs the church made itself (tanda M, 11/12/2026): a design
/// retouched in the sermon design editor and saved «como diseño nuevo», with a
/// name. They are offered in the gallery of every sermon, under «Tus
/// diseños», and can be renamed or deleted there. They live in the settings
/// of the library (one JSON list), so the backup carries them with the rest.
/// A sermon that wears one keeps its own copy in its theme: deleting or
/// renaming the design does not change the sermons that already have it.
/// </summary>
public sealed class OwnSermonDesigns(ISettingsStore settings)
{
    public const string SettingKey = "SermonDesigns.Own";

    /// <summary>The designs saved, in the order they were made.</summary>
    public IReadOnlyList<SermonDesign> All => Parse(settings.Get(SettingKey));

    /// <summary>
    /// Saves <paramref name="design"/> as a design of its own called
    /// <paramref name="name"/>. With <paramref name="replace"/> one with the
    /// same name is overwritten in its place; otherwise the name gets a number
    /// if it is taken («Mi diseño 2»). Returns the design as it was saved.
    /// </summary>
    public SermonDesign Add(SermonDesign design, string name, bool replace = false)
    {
        var list = All.ToList();
        name = Clean(name);
        var at = list.FindIndex(d => SameName(d.Name, name));
        if (at >= 0 && !replace)
        {
            name = UniqueName(name, list.Select(d => d.Name));
            at = -1;
        }

        var saved = design.Complete() with { Name = name, Description = "Tu diseño" };
        if (at >= 0)
            list[at] = saved;
        else
            list.Add(saved);
        Save(list);
        return saved;
    }

    /// <summary>True when a design of its own already has that name.</summary>
    public bool Has(string name) => All.Any(d => SameName(d.Name, Clean(name)));

    /// <summary>Renames a design; false when there is none by that name or the new one is taken.</summary>
    public bool Rename(string name, string newName)
    {
        var list = All.ToList();
        var at = list.FindIndex(d => SameName(d.Name, name));
        newName = Clean(newName);
        if (at < 0 || list.Where((_, i) => i != at).Any(d => SameName(d.Name, newName)))
            return false;
        list[at] = list[at] with { Name = newName };
        Save(list);
        return true;
    }

    /// <summary>Deletes a design; the sermons that wear it keep their copy.</summary>
    public bool Delete(string name)
    {
        var list = All.ToList();
        if (list.RemoveAll(d => SameName(d.Name, name)) == 0)
            return false;
        Save(list);
        return true;
    }

    /// <summary>
    /// The design of its own <paramref name="wearing"/> is, when it is one:
    /// the same look, whatever the name it had when the sermon got it.
    /// </summary>
    public static SermonDesign? Find(IEnumerable<SermonDesign> own, SermonDesign? wearing)
    {
        if (wearing is null)
            return null;
        var look = Plain(wearing);
        return own.FirstOrDefault(d => d.Name == wearing.Name && Plain(d) == look)
               ?? own.FirstOrDefault(d => Plain(d) == look);
    }

    /// <summary>A name not in <paramref name="taken"/>: the same, or with the first free number.</summary>
    public static string UniqueName(string name, IEnumerable<string> taken)
    {
        var used = taken.ToList();
        if (!used.Any(t => SameName(t, name)))
            return name;
        for (var n = 2; ; n++)
        {
            var candidate = $"{name} {n}";
            if (!used.Any(t => SameName(t, candidate)))
                return candidate;
        }
    }

    /// <summary>The list read back from the setting; empty when there is none or it is not a list.</summary>
    public static IReadOnlyList<SermonDesign> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];
        try
        {
            var texts = JsonSerializer.Deserialize<List<string>>(json) ?? [];
            return texts.Select(SermonDesign.FromJson).OfType<SermonDesign>().ToList();
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public static string ToSetting(IEnumerable<SermonDesign> designs) =>
        JsonSerializer.Serialize(designs.Select(d => d.ToJson()).ToList());

    private void Save(IEnumerable<SermonDesign> list) => settings.Set(SettingKey, ToSetting(list));

    private static SermonDesign Plain(SermonDesign d) =>
        d.Complete() with { Name = string.Empty, Description = string.Empty };

    private static string Clean(string name)
    {
        name = name.Trim();
        return name.Length == 0 ? "Mi diseño" : name;
    }

    private static bool SameName(string a, string b) =>
        string.Equals(a.Trim(), b.Trim(), StringComparison.CurrentCultureIgnoreCase);
}
