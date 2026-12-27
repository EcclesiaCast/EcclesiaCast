using EcclesiaCast.Core.Ui;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// Keys the operator gives to actions in Ajustes → Atajos (tanda 10, issue
/// #52): the stage layouts, the stopwatch, the section timer and the
/// countdown. They start empty and never take a key the program already uses.
/// </summary>
public partial class MainViewModel
{
    private ShortcutMap? _shortcuts;

    /// <summary>The keys given so far, read the first time they are needed.</summary>
    public ShortcutMap Shortcuts => _shortcuts ??= LoadShortcuts();

    private ShortcutMap LoadShortcuts()
    {
        var map = ShortcutMap.Load(_settings);
        if (map.ForgetMissingStageLayouts(_stageLayouts.Select(l => l.Name)))
            map.Save(_settings);
        return map;
    }

    /// <summary>What Ajustes → Atajos lists: one line per stage layout, then the timers.</summary>
    public IReadOnlyList<ShortcutAction> ShortcutActions()
    {
        // A layout deleted or renamed since the last time lets go of its key.
        if (Shortcuts.ForgetMissingStageLayouts(_stageLayouts.Select(l => l.Name)))
            SaveShortcuts();
        return ShortcutCatalog.All(_stageLayouts.Select(l => l.Name));
    }

    /// <summary>The name an action has in the list, for the «ya es el atajo de…» notice.</summary>
    public string ShortcutActionName(string actionId) =>
        ShortcutCatalog.StageLayoutOf(actionId) is { } layout
            ? ShortcutCatalog.ForStageLayout(layout).Name
            : ShortcutCatalog.Fixed.FirstOrDefault(a => a.Id == actionId)?.Name ?? actionId;

    /// <summary>Gives (or takes away, with null) a key; returns why not, or null when it was saved.</summary>
    public string? AssignShortcut(string actionId, ShortcutGesture? gesture)
    {
        var problem = Shortcuts.Set(actionId, gesture, ShortcutActionName);
        if (problem is null)
            SaveShortcuts();
        return problem;
    }

    private void SaveShortcuts() => Shortcuts.Save(_settings);

    /// <summary>
    /// Runs the action that has this key. False when no action has it, so the
    /// key goes on to do whatever it does in the window.
    /// </summary>
    public bool RunShortcut(ShortcutGesture gesture)
    {
        if (Shortcuts.Count == 0 || Shortcuts.ActionFor(gesture) is not { } action)
            return false;

        if (ShortcutCatalog.StageLayoutOf(action) is { } name)
        {
            var layout = _stageLayouts.FirstOrDefault(l => l.Name == name);
            if (layout is null)
                StatusText = string.Format(Textos.Atajos_EscenarioNoExiste, gesture, FactoryNames.Name(FactoryKind.Stage, name));
            else if (ReferenceEquals(layout, ActiveStageLayout))
                StatusText = string.Format(Textos.Atajos_EscenarioYaPuesto, FactoryNames.Name(FactoryKind.Stage, layout.Name));
            else
                SelectStageLayout(layout);
            return true;
        }

        switch (action)
        {
            case ShortcutCatalog.StageToggle:
                ToggleStage();
                break;
            case ShortcutCatalog.StopwatchToggle:
                ToggleStopwatch();
                StatusText = Clocks.Stopwatch.IsRunning ? Textos.Atajos_CronometroEnMarcha : Textos.Atajos_CronometroEnPausa;
                break;
            case ShortcutCatalog.StopwatchReset:
                ResetStopwatch();
                StatusText = Textos.Atajos_CronometroEnCero;
                break;
            case ShortcutCatalog.SectionToggle:
                if (!Clocks.HasSection)
                    StatusText = Textos.Atajos_SinSeccion;
                ToggleSectionTimer();
                break;
            case ShortcutCatalog.SectionNext:
                NextSectionTimer();
                break;
            case ShortcutCatalog.SectionAddMinute:
                AddMinuteToSection();
                break;
            case ShortcutCatalog.SectionTakeMinute:
                TakeMinuteFromSection();
                break;
            case ShortcutCatalog.CountdownPause:
                ToggleCountdownPause();
                break;
            case ShortcutCatalog.CountdownAdd30:
                AddCountdownTime("30");
                break;
            case ShortcutCatalog.CountdownAdd60:
                AddCountdownTime("60");
                break;
            case ShortcutCatalog.CountdownStop:
                StopCountdown();
                break;
            default:
                return false;
        }

        return true;
    }
}
