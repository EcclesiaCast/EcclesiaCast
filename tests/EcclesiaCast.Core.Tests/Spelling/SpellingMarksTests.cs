using EcclesiaCast.Core.Spelling;

namespace EcclesiaCast.Core.Tests.Spelling;

/// <summary>The marks of a box while it is written in.</summary>
public sealed class SpellingMarksTests
{
    /// <summary>A checker that finds wrong every word with an «x».</summary>
    private static IEnumerable<TextRange> Wrong(string text, TextRange range) =>
        SpellingText.Words(text, range).Where(w => text.Substring(w.Start, w.Length).Contains('x'));

    private static void Check(SpellingMarks marks)
    {
        if (marks.Take() is { } range)
            Assert.True(marks.Put(range, Wrong(marks.Text, range)));
    }

    private static string Marked(SpellingMarks marks) =>
        string.Join("|", marks.Marks.Select(m => marks.Text.Substring(m.Start, m.Length)));

    [Fact]
    public void A_change_moves_the_marks_after_it_and_checks_only_its_line()
    {
        var marks = new SpellingMarks();
        marks.Change("axa uno\ndos bxb\ncxc tres");
        Check(marks);
        Assert.Equal("axa|bxb|cxc", Marked(marks));

        marks.Change("axa uno\ndoscientos bxb\ncxc tres");
        // Before anything is checked, the marks are already on their words.
        Assert.Equal("axa|bxb|cxc", Marked(marks));
        var range = marks.Take()!.Value;
        Assert.Equal("doscientos bxb", marks.Text.Substring(range.Start, range.Length));
        Assert.True(marks.Put(range, Wrong(marks.Text, range)));
        Assert.Equal("axa|bxb|cxc", Marked(marks));
        Assert.Null(marks.Pending);
    }

    [Fact]
    public void A_word_being_changed_loses_its_mark()
    {
        var marks = new SpellingMarks();
        marks.Change("uno axa dos");
        Check(marks);
        marks.Change("uno axas dos");
        Assert.Empty(marks.Marks);
        Check(marks);
        Assert.Equal("axas", Marked(marks));
    }

    [Fact]
    public void What_was_found_in_an_older_text_is_left_out_and_checked_again()
    {
        var marks = new SpellingMarks();
        marks.Change("axa\nbxb");
        var range = marks.Take()!.Value;
        var found = Wrong(marks.Text, range).ToList();

        marks.Change("¡axa\nbxb");
        Assert.False(marks.Put(range, found));
        Check(marks);
        Assert.Equal("axa|bxb", Marked(marks));
    }

    [Fact]
    public void Another_text_and_a_new_word_in_the_dictionary()
    {
        var marks = new SpellingMarks();
        marks.Change("axa bxb");
        Check(marks);
        marks.Change("");
        Assert.Empty(marks.Marks);
        Check(marks);
        marks.Change("cxc");
        Check(marks);
        Assert.Equal("cxc", Marked(marks));

        marks.ChangeAll();
        var all = marks.Take()!.Value;
        Assert.True(marks.Put(all, []));
        Assert.Empty(marks.Marks);
    }

    /// <summary>Any row of changes, checked now and then, ends as checking the whole text at once.</summary>
    [Fact]
    public void Writing_at_random_ends_as_checking_it_all()
    {
        var random = new Random(28);
        for (var round = 0; round < 300; round++)
        {
            var marks = new SpellingMarks();
            var text = string.Empty;
            (TextRange Range, List<TextRange> Found)? late = null;
            for (var step = 0; step < 40; step++)
            {
                var at = random.Next(text.Length + 1);
                var gone = random.Next(Math.Min(6, text.Length - at) + 1);
                var added = string.Concat(Enumerable.Range(0, random.Next(5)).Select(_ => "axe \nb"[random.Next(6)]));
                text = text.Remove(at, gone).Insert(at, added);
                marks.Change(text);

                // The marks that stay are always on a word that is wrong.
                foreach (var mark in marks.Marks)
                    Assert.Contains('x', text.Substring(mark.Start, mark.Length));

                if (late is { } answer)
                    marks.Put(answer.Range, answer.Found);
                late = null;
                if (random.Next(3) == 0 && marks.Take() is { } range)
                {
                    var found = Wrong(text, range).ToList();
                    if (random.Next(2) == 0)
                        Assert.True(marks.Put(range, found));
                    else
                        late = (range, found);
                }
            }

            if (late is { } last)
                marks.Put(last.Range, last.Found);
            Check(marks);
            Assert.Equal(Wrong(text, new TextRange(0, text.Length)), marks.Marks);
        }
    }

    [Fact]
    public void The_word_at_a_place()
    {
        var marks = new SpellingMarks();
        marks.Change("uno axa dos");
        Check(marks);
        Assert.Null(marks.At(1));
        Assert.Equal(new TextRange(4, 3), marks.At(4));
        Assert.Equal(new TextRange(4, 3), marks.At(7));
        marks.Remove(w => w == "axa");
        Assert.Empty(marks.Marks);
    }
}
