using EcclesiaCast.Core.Displays;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// Keeping the output and the stage off the operator's screen, where the
/// interface asks for it (<c>IOperatorScreen.GuardsTheChoice</c>, the Avalonia
/// program). WPF chooses as it always did and nothing here runs for it.
/// </summary>
public sealed partial class MainViewModel
{
    /// <summary>Beside the name of the screen, which monitor it was: Windows gives its numbers out again.</summary>
    private const string OutputMonitorKey = "output.monitor";
    private const string StageMonitorKey = "stage.monitor";

    /// <summary>The program picked it, not the operator nor what was remembered.</summary>
    private bool _outputGuessed;
    private bool _stageGuessed;

    partial void OnSelectedStageDisplayChanged(DisplayOption? value)
    {
        if (!_refreshingDisplays)
            _stageGuessed = false;
    }

    /// <summary>
    /// The name to look for in the new list: the screen chosen now, wherever it
    /// went, or the one remembered. Empty (which no screen is called) when it
    /// is gone or cannot be trusted.
    /// </summary>
    private string? GuardedName(DisplayOption? current, IReadOnlyList<DisplayInfo> all, string? remembered,
        string noteKey, ref bool guessed)
    {
        if (current is { BroadcastOnly: false, Floating: false })
        {
            if (DisplayMemory.Find(current.Info, all) is { } same)
                return same.DeviceName;
            guessed = true;
            return string.Empty;
        }

        if (current is not null)
            return current.Info.DeviceName;

        (var name, guessed) = DisplayMemory.Recall(remembered, _settings.Get(noteKey), all);
        if (guessed && all.FirstOrDefault(d => d.DeviceName == name) is { } doubtful && _operatorScreen.Holds(doubtful))
            return string.Empty;
        if (all.All(d => d.DeviceName != name))
            guessed = true;
        return name;
    }

    private void RememberMonitor(string key, DisplayInfo display)
    {
        if (_operatorScreen.GuardsTheChoice)
            _settings.Set(key, DisplayMemory.MonitorNote(display) ?? string.Empty);
    }

    /// <summary>
    /// The operator's window is on its screen. Until now it was taken to be on
    /// the main one, and it may have come back on another: an output or a stage
    /// that the program had picked there by itself is picked again. What the
    /// operator chose is left alone.
    /// </summary>
    public void OperatorPlaced()
    {
        if (!_operatorScreen.GuardsTheChoice || IsProjecting || IsStageVisible)
            return;

        var output = _outputGuessed && SelectedDisplay is { BroadcastOnly: false, Floating: false } o && _operatorScreen.Holds(o.Info);
        var stage = _stageGuessed && SelectedStageDisplay is { } s
            // With the output going elsewhere, the stage gives way to it.
            && (output || _operatorScreen.Holds(s.Info));
        if (!output && !stage)
            return;

        _refreshingDisplays = true;
        if (output)
            SelectedDisplay = null;
        if (stage)
            SelectedStageDisplay = null;
        _refreshingDisplays = false;
        RefreshDisplays();
    }
}
