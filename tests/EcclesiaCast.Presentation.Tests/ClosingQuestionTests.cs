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
    public void When_the_system_is_ending_nobody_is_asked()
    {
        var question = new ClosingQuestion();

        Assert.Equal(ClosingStep.Close, question.Requested(systemEnding: true));

        // Not even while the question is up: the system does not wait.
        Assert.Equal(ClosingStep.AskFirst, question.Requested(systemEnding: false));
        Assert.Equal(ClosingStep.Close, question.Requested(systemEnding: true));
    }
}
