using EcclesiaCast.Core.Displays;

namespace EcclesiaCast.Presentation.Platform;

/// <summary>
/// Which screen holds the operator panel. A fullscreen window sent there
/// covers the panel it was started from.
/// </summary>
public interface IOperatorScreen
{
    /// <summary>True when that display is the one holding the operator window.</summary>
    bool Holds(DisplayInfo display);

    /// <summary>
    /// When the remembered screen is not there, keep the output and the stage
    /// off the operator's screen. The Avalonia program; WPF chooses as it
    /// always did.
    /// </summary>
    bool GuardsTheChoice => false;
}
