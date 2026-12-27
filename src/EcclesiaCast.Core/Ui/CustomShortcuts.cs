using EcclesiaCast.Core.Localization;
using System.Text.Json;
using EcclesiaCast.Core.Abstractions;

namespace EcclesiaCast.Core.Ui;

/// <summary>
/// A key the operator can give to an action (tanda 10, issue #52): F5 to F12,
/// or Ctrl (with or without Shift) and a letter or a number. <see cref="Key"/>
/// is «F7», «B» or «3».
/// </summary>
public readonly record struct ShortcutGesture(bool Ctrl, bool Shift, string Key)
{
    /// <summary>«Ctrl+Shift+3», «F7»: what the operator reads and what is saved.</summary>
    public override string ToString() =>
        (Ctrl ? "Ctrl+" : string.Empty) + (Shift ? "Shift+" : string.Empty) + Key;

    /// <summary>Back from <see cref="ToString"/>; null when the text is not one.</summary>
    public static ShortcutGesture? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            return null;

        bool ctrl = false, shift = false;
        foreach (var part in parts[..^1])
        {
            if (part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase))
                ctrl = true;
            else if (part.Equals("Shift", StringComparison.OrdinalIgnoreCase))
                shift = true;
            else
                return null;
        }

        return new ShortcutGesture(ctrl, shift, parts[^1].ToUpperInvariant());
    }
}

/// <summary>Which keys can be given, and why the others cannot.</summary>
public static class ShortcutRules
{
    private static string WhatIsAllowed => Say.T("Usá F5 a F12, o Ctrl con una letra o un número (también con Shift).");

    /// <summary>
    /// Null when the key can be given to an action; otherwise, in words for
    /// the operator, why not. <paramref name="key"/> is «F7», «B», «3», or
    /// any other key's name («Escape», «Left», «Space»).
    /// </summary>
    public static string? Check(bool ctrl, bool shift, bool alt, string key)
    {
        key = (key ?? string.Empty).Trim().ToUpperInvariant();

        if (alt)
            return Say.T("Alt abre los menús del programa. ") + WhatIsAllowed;

        switch (key)
        {
            case "F1": return Say.T("F1 ya es Black (pantalla negra). ") + WhatIsAllowed;
            case "F2": return Say.T("F2 ya es Clear (sacar la letra). ") + WhatIsAllowed;
            case "F3": return Say.T("F3 ya es Logo. ") + WhatIsAllowed;
            case "F4": return Say.T("F4 ya es Sin fondo. ") + WhatIsAllowed;
            case "F10": return Say.T("F10 abre el menú en Windows. ") + WhatIsAllowed;
        }

        if (IsFunctionKey(key, out var number))
            return number is >= 5 and <= 12 ? null : WhatIsAllowed;

        if (!IsLetterOrDigit(key))
            return Say.T("Esa tecla ya la usa el programa o Windows. ") + WhatIsAllowed;

        if (!ctrl)
            return Say.T("Una letra o un número solos sirven para escribir: sumale Ctrl. ") + WhatIsAllowed;

        if (shift)
            return key == "Z" ? Say.T("Ctrl+Shift+Z rehace lo escrito en las cajas de texto. ") + WhatIsAllowed : null;

        return key switch
        {
            "K" or "F" => Say.F("Ctrl+{0} ya es «Buscar en todo». ", key) + WhatIsAllowed,
            "Z" => Say.T("Ctrl+Z ya es Deshacer. ") + WhatIsAllowed,
            "Y" => Say.T("Ctrl+Y ya es Rehacer. ") + WhatIsAllowed,
            "A" => Say.T("Ctrl+A ya elige todo (los medios, o el texto de una caja). ") + WhatIsAllowed,
            "C" => Say.T("Ctrl+C ya es Copiar. ") + WhatIsAllowed,
            "V" => Say.T("Ctrl+V ya es Pegar. ") + WhatIsAllowed,
            "X" => Say.T("Ctrl+X ya es Cortar. ") + WhatIsAllowed,
            _ => null,
        };
    }

    public static string? Check(ShortcutGesture gesture) =>
        Check(gesture.Ctrl, gesture.Shift, alt: false, gesture.Key);

    private static bool IsFunctionKey(string key, out int number)
    {
        number = 0;
        return key.Length is 2 or 3 && key[0] == 'F' && int.TryParse(key.AsSpan(1), out number);
    }

    private static bool IsLetterOrDigit(string key) =>
        key.Length == 1 && (key[0] is >= 'A' and <= 'Z' || char.IsAsciiDigit(key[0]));
}

/// <summary>An action that can carry a shortcut.</summary>
public sealed record ShortcutAction(string Id, string Name, string Group);

/// <summary>The actions offered in Ajustes → Atajos.</summary>
public static class ShortcutCatalog
{
    public const string StageToggle = "stage.toggle";
    public const string StopwatchToggle = "stopwatch.toggle";
    public const string StopwatchReset = "stopwatch.reset";
    public const string SectionToggle = "section.toggle";
    public const string SectionNext = "section.next";
    public const string SectionAddMinute = "section.addMinute";
    public const string SectionTakeMinute = "section.takeMinute";
    public const string CountdownPause = "countdown.pause";
    public const string CountdownAdd30 = "countdown.add30";
    public const string CountdownAdd60 = "countdown.add60";
    public const string CountdownStop = "countdown.stop";

    /// <summary>Followed by the layout's name: «stage.layout:Cantantes».</summary>
    public const string StageLayoutPrefix = "stage.layout:";

    private static string StageGroup => Say.T("Escenario");
    private static string TimesGroup => Say.T("Tiempos");
    private static string CountdownGroup => Say.T("Cuenta regresiva");

    public static IReadOnlyList<ShortcutAction> Fixed =>
    [
        new(StageToggle, Say.T("Prender o apagar la pantalla del escenario"), StageGroup),
        new(StopwatchToggle, Say.T("Cronómetro: arrancar o pausar"), TimesGroup),
        new(StopwatchReset, Say.T("Cronómetro: volver a cero"), TimesGroup),
        new(SectionToggle, Say.T("Temporizador de la sección: arrancar o pausar"), TimesGroup),
        new(SectionNext, Say.T("Temporizador: pasar a la sección siguiente"), TimesGroup),
        new(SectionAddMinute, Say.T("Temporizador: sumar un minuto"), TimesGroup),
        new(SectionTakeMinute, Say.T("Temporizador: restar un minuto"), TimesGroup),
        new(CountdownPause, Say.T("Pausar o seguir"), CountdownGroup),
        new(CountdownAdd30, Say.T("Sumar 30 segundos"), CountdownGroup),
        new(CountdownAdd60, Say.T("Sumar 1 minuto"), CountdownGroup),
        new(CountdownStop, Say.T("Detener"), CountdownGroup),
    ];

    public static ShortcutAction ForStageLayout(string layoutName) =>
        new(StageLayoutPrefix + layoutName, Say.F("Poner el escenario «{0}»", Say.T(layoutName)), StageGroup);

    /// <summary>The stage layouts first (one per layout), then the fixed ones.</summary>
    public static IReadOnlyList<ShortcutAction> All(IEnumerable<string> stageLayoutNames)
    {
        var all = new List<ShortcutAction> { Fixed[0] };
        all.AddRange(stageLayoutNames.Select(ForStageLayout));
        all.AddRange(Fixed.Skip(1));
        return all;
    }

    /// <summary>The layout name of a «stage.layout:…» action, or null.</summary>
    public static string? StageLayoutOf(string actionId) =>
        actionId.StartsWith(StageLayoutPrefix, StringComparison.Ordinal) ? actionId[StageLayoutPrefix.Length..] : null;
}

/// <summary>
/// The keys the operator gave to actions. They all start empty: nobody's
/// keyboard changes until they choose one. Saved as one JSON setting.
/// </summary>
public sealed class ShortcutMap
{
    public const string SettingsKey = "shortcuts.custom";

    private readonly Dictionary<string, ShortcutGesture> _byAction = new(StringComparer.Ordinal);

    public int Count => _byAction.Count;

    public ShortcutGesture? For(string actionId) =>
        _byAction.TryGetValue(actionId, out var gesture) ? gesture : null;

    /// <summary>The action that has this key, or null.</summary>
    public string? ActionFor(ShortcutGesture gesture) =>
        _byAction.FirstOrDefault(pair => pair.Value == gesture).Key;

    /// <summary>
    /// Gives the key to the action (or takes its key away with null). Returns
    /// why not when the key cannot be used or another action already has it;
    /// <paramref name="nameOf"/> turns that action's id into its name.
    /// </summary>
    public string? Set(string actionId, ShortcutGesture? gesture, Func<string, string>? nameOf = null)
    {
        if (gesture is not { } key)
        {
            _byAction.Remove(actionId);
            return null;
        }

        if (ShortcutRules.Check(key) is { } reason)
            return reason;

        if (ActionFor(key) is { } owner && owner != actionId)
            return Say.F("{0} ya es el atajo de «{1}». Sacáselo primero o elegí otro.", key, nameOf?.Invoke(owner) ?? owner);

        _byAction[actionId] = key;
        return null;
    }

    /// <summary>
    /// Frees the keys of stage layouts that no longer exist (deleted or
    /// renamed in the designer), so no hidden action keeps a key busy.
    /// True when something was freed.
    /// </summary>
    public bool ForgetMissingStageLayouts(IEnumerable<string> existing)
    {
        var names = existing.ToHashSet(StringComparer.Ordinal);
        var gone = _byAction.Keys
            .Where(id => ShortcutCatalog.StageLayoutOf(id) is { } name && !names.Contains(name))
            .ToList();
        foreach (var id in gone)
            _byAction.Remove(id);
        return gone.Count > 0;
    }

    public string Serialize() =>
        JsonSerializer.Serialize(_byAction.ToDictionary(p => p.Key, p => p.Value.ToString()));

    /// <summary>Damaged text, keys that are no longer allowed and repeated keys are left out.</summary>
    public static ShortcutMap Parse(string? json)
    {
        var map = new ShortcutMap();
        if (string.IsNullOrWhiteSpace(json))
            return map;

        try
        {
            var saved = JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? [];
            foreach (var (action, text) in saved)
            {
                if (!string.IsNullOrWhiteSpace(action) && ShortcutGesture.Parse(text) is { } key)
                    map.Set(action, key);
            }
        }
        catch (JsonException)
        {
        }

        return map;
    }

    public static ShortcutMap Load(ISettingsStore settings) => Parse(settings.Get(SettingsKey));

    public void Save(ISettingsStore settings) => settings.Set(SettingsKey, Serialize());
}
