using Avalonia.Controls;
using Avalonia.Threading;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// Before the window closes, the comments when it is their turn, as WPF's
/// Closing does (FeedbackCoordinator.AskOnClosing). WPF waits for the answer
/// inside Closing; here the close is held back, the question is asked from
/// the queue and the window closes when it is answered. When to ask, wait or
/// close is <see cref="ClosingQuestion"/>'s.
/// </summary>
public sealed partial class MainWindow
{
    private readonly ClosingQuestion _closingQuestion = new();
    private bool _isClosed;

    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        // Nothing to ask with: closes at once (the tests and the benches).
        if (_dialogs is null)
            return;

        // The system shutting down, or the program closing itself (restoring
        // a copy): nobody is asked and nobody waits.
        var systemEnding = e.CloseReason is WindowCloseReason.OSShutdown or WindowCloseReason.ApplicationShutdown;
        switch (_closingQuestion.Requested(systemEnding))
        {
            case ClosingStep.AskFirst:
                e.Cancel = true;
                Dispatcher.UIThread.Post(AskThenClose);
                break;
            case ClosingStep.Wait:
                // A second close while the question is up: it is the same one.
                e.Cancel = true;
                break;
        }
    }

    private void AskThenClose()
    {
        try
        {
            if (!_isClosed)
                _dialogs?.AskOnClosing();
        }
        finally
        {
            _closingQuestion.Answered();
            if (!_isClosed)
                Close();
        }
    }
}
