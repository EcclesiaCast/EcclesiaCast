namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// Where the accent stroke of a block of words goes (tanda I, 10/12/2026):
/// a short thick rule under the words, or a bar down their left side.
/// </summary>
public enum BarPlace
{
    None,

    /// <summary>A bar as tall as the words, down their left side.</summary>
    Left,

    /// <summary>A short rule just under the words, on their side.</summary>
    Under,
}
