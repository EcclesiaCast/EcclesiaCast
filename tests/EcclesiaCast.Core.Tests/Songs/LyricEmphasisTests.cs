using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using Xunit;

namespace EcclesiaCast.Core.Tests.Songs;

public class LyricEmphasisTests
{
    [Fact]
    public void Words_between_asterisks_are_stressed_and_the_marks_go()
    {
        var (text, marks) = LyricEmphasis.Parse("Santo es el *Señor*, *Dios eterno*");

        Assert.Equal("Santo es el Señor, Dios eterno", text);
        Assert.Equal([new TextSpan(12, 5), new TextSpan(19, 11)], marks.Spans);
    }

    [Fact]
    public void Text_without_marks_comes_back_as_it_is()
    {
        var (text, marks) = LyricEmphasis.Parse("Cuán grande es Él");

        Assert.Equal("Cuán grande es Él", text);
        Assert.True(marks.IsEmpty);
    }

    [Theory]
    [InlineData("Coro x2 *")]
    [InlineData("* nota al pie")]
    [InlineData("5 * 3 = 15")]
    [InlineData("**")]
    [InlineData("*abierto sin cerrar")]
    public void A_lone_or_spaced_asterisk_stays_in_the_text(string lyric)
    {
        var (text, marks) = LyricEmphasis.Parse(lyric);

        Assert.Equal(lyric, text);
        Assert.True(marks.IsEmpty);
    }

    [Fact]
    public void A_pair_never_spans_two_lines()
    {
        var (text, marks) = LyricEmphasis.Parse("*Santo\nsanto*");

        Assert.Equal("*Santo\nsanto*", text);
        Assert.True(marks.IsEmpty);
    }

    [Fact]
    public void Marks_count_positions_on_later_lines_without_the_asterisks()
    {
        var (text, marks) = LyricEmphasis.Parse("*Cristo* vive\nen *mí*");

        Assert.Equal("Cristo vive\nen mí", text);
        Assert.Equal([new TextSpan(0, 6), new TextSpan(15, 2)], marks.Spans);
        Assert.Equal("mí", text.Substring(marks.Spans[1].Start, marks.Spans[1].Length));
    }

    [Fact]
    public void Stressing_a_selection_widens_it_to_whole_words()
    {
        // «ño» of «Señor» selected.
        var (text, start, length) = LyricEmphasis.Toggle("Santo es el Señor", 14, 2);

        Assert.Equal("Santo es el *Señor*", text);
        Assert.Equal("Señor", text.Substring(start, length));
    }

    [Fact]
    public void Stressing_again_inside_the_words_takes_the_marks_off()
    {
        var (text, start, length) = LyricEmphasis.Toggle("Santo es el *Señor*", 14, 0);

        Assert.Equal("Santo es el Señor", text);
        Assert.Equal("Señor", text.Substring(start, length));
    }

    [Fact]
    public void A_selection_across_lines_is_left_alone()
    {
        var (text, _, _) = LyricEmphasis.Toggle("Santo\nsanto", 0, 11);

        Assert.Equal("Santo\nsanto", text);
    }

    [Fact]
    public void Spaces_at_the_edges_of_a_selection_stay_outside_the_marks()
    {
        var (text, _, _) = LyricEmphasis.Toggle("es el Señor ", 5, 7);

        Assert.Equal("es el *Señor* ", text);
    }

    [Fact]
    public void Strip_gives_the_text_as_it_is_read()
    {
        Assert.Equal("Santo es el Señor", LyricEmphasis.Strip("Santo es el *Señor*"));
        Assert.True(LyricEmphasis.HasMarks("el *Señor*"));
        Assert.False(LyricEmphasis.HasMarks("x2 *"));
    }

    [Fact]
    public void Marks_with_the_same_words_are_equal_so_the_slide_is_the_same()
    {
        var a = new SlideContent("Santo es el Señor", Emphasis: LyricEmphasis.Parse("Santo es el *Señor*").Marks);
        var b = new SlideContent("Santo es el Señor", Emphasis: LyricEmphasis.Parse("Santo es el *Señor*").Marks);

        Assert.Equal(a, b);
        Assert.NotEqual(a, a with { Emphasis = EmphasisMarks.None });
    }

    [Fact]
    public void Marks_are_cut_to_a_shorter_text()
    {
        var marks = new EmphasisMarks([new TextSpan(2, 10), new TextSpan(20, 3)]);

        Assert.Equal([new TextSpan(2, 6)], marks.Within(8));
    }
}
