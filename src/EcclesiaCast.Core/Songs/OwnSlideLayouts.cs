using System.Text.Json;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Songs;

/// <summary>A whole slide arrangement saved with a name.</summary>
public sealed record SlideLayout(string Name, SlideOverride Look);

/// <summary>
/// The slide arrangements the church saved to use again: the places and
/// lettering of the words, the extra boxes with their sample texts, and the
/// pictures and shapes. Unlike a sermon design (<see cref="OwnSermonDesigns"/>,
/// colours and lettering for a whole sermon) it is one slide, whole. They live
/// in the settings of the library, so the backup carries them.
/// </summary>
public sealed class OwnSlideLayouts(ISettingsStore settings)
{
    public const string SettingKey = "SlideLayouts.Own";

    public IReadOnlyList<SlideLayout> All => Parse(settings.Get(SettingKey));

    /// <summary>
    /// Saves a slide's arrangement. One with the same name is replaced when
    /// <paramref name="replace"/>; otherwise the new one gets a number.
    /// </summary>
    public SlideLayout Add(SlideOverride look, string name, bool replace = false)
    {
        var list = All.ToList();
        name = name.Trim();
        if (name.Length == 0)
            name = "Mi diseño";

        var at = list.FindIndex(l => SameName(l.Name, name));
        if (at >= 0 && !replace)
        {
            name = OwnSermonDesigns.UniqueName(name, list.Select(l => l.Name));
            at = -1;
        }

        // The verses of a slide and its second version are that passage's, not part of an arrangement.
        var boxes = look.TextBoxes.Where(b => !b.SecondVersion).ToList();
        var saved = new SlideLayout(name, look with { Verses = null, BackgroundMediaId = null, Boxes = boxes.Count == 0 ? null : boxes });
        if (at >= 0)
            list[at] = saved;
        else
            list.Add(saved);
        Save(list);
        return saved;
    }

    /// <summary>
    /// «Guardar como diseño»: with a name already used, <paramref name="replace"/>
    /// says whether it is replaced (true) or both are kept (false). Null, the
    /// question closed or Esc: nothing is saved, and nothing comes back.
    /// </summary>
    public SlideLayout? Add(SlideOverride look, string name, Func<bool?> replace) =>
        !Has(name) ? Add(look, name) : replace() is { } answer ? Add(look, name, answer) : null;

    public bool Has(string name) => All.Any(l => SameName(l.Name, name));

    public bool Delete(string name)
    {
        var list = All.ToList();
        if (list.RemoveAll(l => SameName(l.Name, name)) == 0)
            return false;
        Save(list);
        return true;
    }

    /// <summary>
    /// Puts an arrangement on a slide. What is written stays: a box of the
    /// slide with words puts them in the box of the arrangement in the same
    /// place (the sample text stays where the slide had none), the boxes the
    /// slide has beyond those stay, and so do its verses. Where the place is
    /// of the other sort (a code where the arrangement has words, or the other
    /// way round), they go to another place of their sort, or stay as they were.
    /// </summary>
    public static SlideOverride Apply(SlideOverride layout, SlideOverride? target)
    {
        var own = (target?.TextBoxes ?? []).Where(b => !b.SecondVersion).ToList();
        var places = layout.TextBoxes;
        bool Kept(int i) => i < own.Count && !string.IsNullOrWhiteSpace(own[i].Text) && own[i].Qr == places[i].Qr;
        var boxes = places.Select((box, i) => Kept(i) ? box with { Text = own[i].Text } : box).ToList();
        var free = Enumerable.Range(0, places.Count).Where(i => !Kept(i)).ToList();
        var left = new List<SlideTextBox>();
        for (var i = 0; i < own.Count && i < places.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(own[i].Text) || Kept(i))
                continue;

            var at = free.FindIndex(p => places[p].Qr == own[i].Qr);
            if (at < 0)
            {
                left.Add(own[i]);
                continue;
            }

            boxes[free[at]] = boxes[free[at]] with { Text = own[i].Text };
            free.RemoveAt(at);
        }

        boxes.AddRange(own.Skip(places.Count));
        boxes.AddRange(left);
        if (SermonVerses.SecondBoxOf(target) is { } second)
            boxes.Add(second);

        return layout with { Boxes = boxes.Count == 0 ? null : boxes, Verses = target?.Verses, BackgroundMediaId = target?.BackgroundMediaId };
    }

    /// <summary>
    /// True when putting <paramref name="layout"/> on the slide would take away
    /// pictures or shapes it has: the arrangement brings its own, or none.
    /// </summary>
    public static bool TakesElements(SlideOverride layout, SlideOverride? target) =>
        target?.FreeElements.Except(layout.FreeElements).Any() == true;

    public static IReadOnlyList<SlideLayout> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];
        try
        {
            return (JsonSerializer.Deserialize<List<SlideLayout>>(json) ?? [])
                .Where(l => l is { Name: not null, Look: not null })
                .ToList();
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private void Save(List<SlideLayout> list) => settings.Set(SettingKey, JsonSerializer.Serialize(list));

    private static bool SameName(string a, string b) =>
        string.Equals(a.Trim(), b.Trim(), StringComparison.CurrentCultureIgnoreCase);
}
