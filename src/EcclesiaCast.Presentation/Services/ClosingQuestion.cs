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

/// <summary>What the program does with a request to end it that does not come from its main window.</summary>
public enum QuitStep
{
    /// <summary>Let it end now (the system is shutting down).</summary>
    Let,

    /// <summary>Hold it, and close the main window as the operator would: it asks first when it is time.</summary>
    CloseTheWindow,

    /// <summary>Hold it and do nothing: a dialog is waiting for an answer.</summary>
    Ignore,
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

    /// <summary>
    /// The program was asked to end from outside the main window: ⌘Q, «Salir»
    /// of the Mac's Dock, or the system shutting down or logging out. Only the
    /// system ending goes straight through (it is never held up); anything
    /// else does what closing the window does, question included, and while a
    /// dialog is waiting for an answer it is left alone, as a Mac does.
    /// </summary>
    public static QuitStep QuitRequested(bool systemEnding, bool dialogWaiting)
    {
        if (systemEnding)
            return QuitStep.Let;
        return dialogWaiting ? QuitStep.Ignore : QuitStep.CloseTheWindow;
    }

    /// <summary>The question was answered (or there was nothing to ask): the next request closes.</summary>
    public void Answered()
    {
        _asking = false;
        _answered = true;
    }
}
