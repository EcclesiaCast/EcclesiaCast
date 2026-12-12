using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>The question before the main window of the Mac closes (batch 19b).</summary>
public sealed class ClosingQuestionTests
{
    [Fact]
    public void The_first_request_asks_a_second_one_waits_and_after_the_answer_it_closes()
    {
        var question = new ClosingQuestion();

        Assert.Equal(ClosingStep.AskFirst, question.Requested(systemEnding: false));
        Assert.Equal(ClosingStep.Wait, question.Requested(systemEnding: false));

        question.Answered();

        Assert.Equal(ClosingStep.Close, question.Requested(systemEnding: false));
        Assert.Equal(ClosingStep.Close, question.Requested(systemEnding: false));
    }

    [Fact]
    public void Quit_from_outside_the_window_closes_it_unless_the_system_is_ending_or_a_dialog_waits()
    {
        // ⌘Q or the Dock: the window closes as the operator would (question included).
        Assert.Equal(QuitStep.CloseTheWindow, ClosingQuestion.QuitRequested(systemEnding: false, dialogWaiting: false));
        // A dialog is waiting for its answer: nothing happens, as on a Mac.
        Assert.Equal(QuitStep.Ignore, ClosingQuestion.QuitRequested(systemEnding: false, dialogWaiting: true));
        // The system shutting down is never held up, not even with a dialog open.
        Assert.Equal(QuitStep.Let, ClosingQuestion.QuitRequested(systemEnding: true, dialogWaiting: false));
        Assert.Equal(QuitStep.Let, ClosingQuestion.QuitRequested(systemEnding: true, dialogWaiting: true));
    }

    [Fact]
    public void When_the_system_is_ending_nobody_is_asked()
    {
        var question = new ClosingQuestion();

        Assert.Equal(ClosingStep.Close, question.Requested(systemEnding: true));

        // Not even while the question is up: the system does not wait.
        Assert.Equal(ClosingStep.AskFirst, question.Requested(systemEnding: false));
        Assert.Equal(ClosingStep.Close, question.Requested(systemEnding: true));
    }
}
