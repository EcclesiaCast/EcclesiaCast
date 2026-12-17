namespace EcclesiaCast.Presentation.Platform;

/// <summary>What the installer asked the operator and left written down for the program.</summary>
public interface IInstallerSettings
{
    /// <summary>
    /// The answer the installer left under <paramref name="valueName"/> (as
    /// «PC de bajo rendimiento» or «contar que se usa»), or null when there is
    /// none (or it cannot be read).
    /// </summary>
    string? ReadChoice(string valueName);
}
