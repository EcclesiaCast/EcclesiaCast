namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// Who turned a screen (the output or the stage) on while the test pattern of
/// «Pantalla LED» is up. One the pattern turned on goes off with it, unless
/// the operator sent something there or turned it on in the meantime.
/// </summary>
public sealed class PatternScreen
{
    private bool _patterns;

    /// <summary>The pattern came up on a screen that was off, and turned it on.</summary>
    public void TurnedOn() => _patterns = true;

    /// <summary>The operator projected something on it, or turned it on: it is no longer the pattern's.</summary>
    public void Taken() => _patterns = false;

    /// <summary>
    /// The program goes on by itself (a video ended, the countdown reached
    /// zero): whoever had the screen still has it, whatever goes up.
    /// </summary>
    public void ByItself(Action follows)
    {
        var patterns = _patterns;
        follows();
        _patterns = patterns;
    }

    /// <summary>The pattern comes off: true when the screen has to go off with it.</summary>
    public bool GoesOff(bool isOn)
    {
        var goes = _patterns && isOn;
        _patterns = false;
        return goes;
    }
}
