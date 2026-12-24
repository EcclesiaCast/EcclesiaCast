using EcclesiaCast.Platform.Windows;

namespace EcclesiaCast.Desktop.Windows.Tests;

/// <summary>What the player says about a song, when the answers come out of order.</summary>
public sealed class NewestAnswerTests
{
    [Fact]
    public void The_song_before_never_lands_over_the_one_that_plays()
    {
        var reads = new NewestAnswer();
        var before = reads.Ask();
        var now = reads.Ask();

        Assert.True(reads.Accept(now));
        Assert.False(reads.Accept(before));
    }

    [Fact]
    public void In_order_every_answer_is_shown_even_with_others_on_their_way()
    {
        var reads = new NewestAnswer();
        var first = reads.Ask();
        var second = reads.Ask();
        reads.Ask();

        Assert.True(reads.Accept(first));
        Assert.True(reads.Accept(second));
    }
}
