namespace EcclesiaCast.Presentation.Services;

/// <summary>What the main window does with a request to close it.</summary>
public enum ClosingStep
{
    /// <summary>Let it close.</summary>
    Close,

    /// <summary>Stay open and ask first; close when the question is answered.</summary>
    AskFirst,

    /// <summary>The question is already up: stay open and ignore this request.</summary>
    Wait,
}

/// <summary>
/// The question before the main window closes (the comments, when it is
/// their turn), for a window that cannot wait inside its own Closing: it
/// stays open, asks, and closes when the answer is in. Asked once; a second
/// request while the question is up does not ask again, and when the system
/// is shutting down nobody is asked. WPF waits inside Closing and needs none of this.
/// </summary>
public sealed class ClosingQuestion
{
    private bool _asking;
    private bool _answered;

    /// <summary>The window was asked to close; <paramref name="systemEnding"/> when the system or the program is ending it.</summary>
    public ClosingStep Requested(bool systemEnding)
    {
        if (systemEnding || _answered)
            return ClosingStep.Close;
        if (_asking)
            return ClosingStep.Wait;

        _asking = true;
        return ClosingStep.AskFirst;
    }

    /// <summary>The question was answered (or there was nothing to ask): the next request closes.</summary>
    public void Answered()
    {
        _asking = false;
        _answered = true;
    }
}
