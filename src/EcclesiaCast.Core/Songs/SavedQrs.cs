using System.Text.Json;
using EcclesiaCast.Core.Abstractions;

namespace EcclesiaCast.Core.Songs;

/// <summary>A QR code kept by name («QR de ofrendas»): the link or text it carries.</summary>
public sealed record SavedQr(string Name, string Content);

/// <summary>
/// The QR codes the church keeps to use again (tanda X). They live in the
/// settings of the library (one JSON list), so the backup carries them.
/// </summary>
public sealed class SavedQrs(ISettingsStore settings)
{
    public const string SettingKey = "Qr.Saved";

    /// <summary>The codes kept, by name.</summary>
    public IReadOnlyList<SavedQr> All => Parse(settings.Get(SettingKey))
        .OrderBy(q => q.Name, StringComparer.CurrentCultureIgnoreCase)
        .ToList();

    /// <summary>Keeps a code; one with the same name is replaced. False when the name or the content is empty.</summary>
    public bool Save(string name, string content)
    {
        name = name.Trim();
        content = content.Trim();
        if (name.Length == 0 || content.Length == 0)
            return false;

        Write([.. All.Where(q => !SameName(q.Name, name)), new SavedQr(name, content)]);
        return true;
    }

    public bool Delete(string name)
    {
        var list = All.ToList();
        if (list.RemoveAll(q => SameName(q.Name, name)) == 0)
            return false;
        Write(list);
        return true;
    }

    /// <summary>The list read back from the setting; empty when there is none or it is not a list.</summary>
    public static IReadOnlyList<SavedQr> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];
        try
        {
            var list = JsonSerializer.Deserialize<List<SavedQr?>>(json) ?? [];
            return list.OfType<SavedQr>()
                .Where(q => !string.IsNullOrWhiteSpace(q.Name) && !string.IsNullOrWhiteSpace(q.Content))
                .ToList();
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private void Write(IReadOnlyList<SavedQr> list) => settings.Set(SettingKey, JsonSerializer.Serialize(list));

    private static bool SameName(string a, string b) =>
        string.Equals(a.Trim(), b.Trim(), StringComparison.CurrentCultureIgnoreCase);
}
