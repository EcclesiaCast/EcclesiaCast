using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;

namespace EcclesiaCast.Core.Tests.Presentation;

public class EmphasisTextTests
{
    private static List<string> Words(string text, IReadOnlyList<TextSpan> spans) =>
        spans.Select(s => text.Substring(s.Start, s.Length)).ToList();

    [Fact]
    public void Words_between_asterisks_come_out_clean_and_marked()
    {
        var (text, spans) = EmphasisText.Parse("Cristo *vive* en mí");

        Assert.Equal("Cristo vive en mí", text);
        Assert.Equal(["vive"], Words(text, spans));
    }

    [Fact]
    public void Several_pairs_and_phrases_on_one_line()
    {
        var (text, spans) = EmphasisText.Parse("*Santo* es el *Señor de todo*");

        Assert.Equal("Santo es el Señor de todo", text);
        Assert.Equal(["Santo", "Señor de todo"], Words(text, spans));
    }

    [Theory]
    [InlineData("5 * 3 * 2")]
    [InlineData("Una estrella *")]
    [InlineData("** nada")]
    [InlineData("*hola \nmundo*")]
    [InlineData("* suelto*")]
    [InlineData("*suelto *")]
    public void Asterisks_that_do_not_mark_a_word_stay_written(string written)
    {
        var (text, spans) = EmphasisText.Parse(written);

        Assert.Equal(written, text);
        Assert.Empty(spans);
    }

    [Fact]
    public void A_lone_asterisk_before_a_pair_stays_and_the_pair_counts()
    {
        var (text, spans) = EmphasisText.Parse("a * b *c*");

        Assert.Equal("a * b c", text);
        Assert.Equal(["c"], Words(text, spans));
    }

    [Fact]
    public void Each_line_has_its_own_pairs()
    {
        var (text, spans) = EmphasisText.Parse("*Aleluya*\nque *vive*");

        Assert.Equal("Aleluya\nque vive", text);
        Assert.Equal(["Aleluya", "vive"], Words(text, spans));
    }

    [Fact]
    public void A_text_without_asterisks_is_the_same_text()
    {
        var (text, spans) = EmphasisText.Parse("Cuán grande es Él");
        Assert.Equal("Cuán grande es Él", text);
        Assert.Empty(spans);
        Assert.Equal(string.Empty, EmphasisText.Parse(null).Text);
    }

    [Fact]
    public void A_slide_from_marked_lyrics_has_no_asterisks()
    {
        var theme = new SlideTheme { Name = "T" };
        var slide = SlideContent.FromMarked("Cristo *vive* en mí", "Título", theme: theme);

        Assert.Equal("Cristo vive en mí", slide.MainText);
        Assert.Equal([new TextSpan(7, 4)], slide.Emphasis);
        Assert.Same(theme, slide.Theme);
        Assert.Equal("Título", slide.Caption);
    }

    [Fact]
    public void Two_slides_with_the_same_emphasis_are_equal()
    {
        var one = SlideContent.FromMarked("Cristo *vive*");
        var two = SlideContent.FromMarked("Cristo *vive*");
        var other = SlideContent.FromMarked("*Cristo* vive");

        Assert.Equal(one, two);
        Assert.Equal(one.GetHashCode(), two.GetHashCode());
        Assert.NotEqual(one, other);
        Assert.NotEqual(one, new SlideContent("Cristo vive"));
    }

    [Fact]
    public void The_toggle_wraps_the_selection()
    {
        const string text = "Cristo vive en mí";

        var (after, start, length) = EmphasisText.ToggleGroups(text, 7, 4);

        Assert.Equal("Cristo *vive* en mí", after);
        Assert.Equal("*vive*", after.Substring(start, length));
    }

    [Fact]
    public void The_toggle_leaves_spaces_outside()
    {
        var (after, _, _) = EmphasisText.ToggleGroups("Cristo vive en mí", 6, 6);

        Assert.Equal("Cristo *vive* en mí", after);
    }

    [Fact]
    public void The_toggle_takes_the_word_under_the_caret()
    {
        var (after, _, _) = EmphasisText.ToggleGroups("Cristo vive en mí", 9, 0);

        Assert.Equal("Cristo *vive* en mí", after);
    }

    [Theory]
    [InlineData(7, 6)]   // the asterisks selected too
    [InlineData(8, 4)]   // only the word
    [InlineData(9, 0)]   // the caret inside it
    public void Pressed_again_the_toggle_takes_the_asterisks_out(int start, int length)
    {
        var (after, at, count) = EmphasisText.ToggleGroups("Cristo *vive* en mí", start, length);

        Assert.Equal("Cristo vive en mí", after);
        Assert.Equal("vive", after.Substring(at, count));
    }

    [Fact]
    public void Over_several_lines_each_line_gets_its_own_pair()
    {
        var (after, _, _) = EmphasisText.ToggleGroups("Santo santo\nSeñor", 0, 17);

        Assert.Equal("*Santo santo*\n*Señor*", after);
        Assert.Equal(["Santo santo", "Señor"], Words(EmphasisText.Strip(after), EmphasisText.Parse(after).Spans));
    }

    [Fact]
    public void Marks_inside_a_selection_become_one_pair()
    {
        var (after, _, _) = EmphasisText.ToggleGroups("el *gran* amor", 0, 14);

        Assert.Equal("*el gran amor*", after);
    }

    /// <summary>
    /// Review of batch 28z: what the editor does. «‹» and «›» are the
    /// ends of the selection (alone, «|» is the caret).
    /// </summary>
    [Theory]
    [InlineData("Cristo ‹vive› en mí", "Cristo ‹*vive*› en mí")]
    [InlineData("Cristo vi|ve en mí", "Cristo ‹*vive*› en mí")]
    [InlineData("Cristo *‹vive›* en mí", "Cristo ‹vive› en mí")]
    [InlineData("Cristo ‹*vive*› en mí", "Cristo ‹vive› en mí")]
    [InlineData("Cristo *vi|ve* en mí", "Cristo ‹vive› en mí")]
    // Part of a marked group, or the caret in it, unmarks it whole.
    [InlineData("*‹uno› dos*", "‹uno dos›")]
    [InlineData("*uno d|os*", "‹uno dos›")]
    [InlineData("a ‹*uno› dos* b", "a ‹uno dos› b")]
    // Words on both sides of the edge of a group: one group.
    [InlineData("a *b ‹c* d› e", "a ‹*b c d*› e")]
    [InlineData("‹el *gran* amor›", "‹*el gran amor*›")]
    // Several lines, one of them marked already; and again, out they all come.
    [InlineData("‹uno\r\n*dos*›\r\ntres", "‹*uno*\r\n*dos*›\r\ntres")]
    [InlineData("‹*uno*\r\n*dos*›\r\ntres", "‹uno\r\ndos›\r\ntres")]
    [InlineData("‹uno\n\ndos›", "‹*uno*\n\n*dos*›")]
    // The section lines name the slides: marked, they would be projected.
    [InlineData("‹[Coro]\r\nCristo vive\r\n\r\n[Estrofa 1]\r\nSan›to", "[Coro]\r\n‹*Cristo vive*\r\n\r\n[Estrofa 1]\r\n*San*›to")]
    [InlineData("[Co|ro]\nCristo", "[Co|ro]\nCristo")]
    // An asterisk of the song that would leave the pair without effect.
    [InlineData("‹5 * 3›", "‹5 * 3›")]
    [InlineData("‹   ›uno", "‹   ›uno")]
    // One beside them would pair with the new mark and leave the other loose.
    [InlineData("*uno-‹dos›", "*uno-‹dos›")]
    [InlineData("*uno ‹dos›", "*uno ‹*dos*›")]
    [InlineData("|", "|")]
    public void The_groups_toggle_leaves_no_loose_asterisk(string before, string expected)
    {
        var (text, start, length) = Read(before);

        var (after, at, count) = EmphasisText.ToggleGroups(text, start, length);

        var (wanted, from, chosen) = Read(expected);
        Assert.Equal(wanted, after);
        if (wanted != text)
            Assert.Equal((from, chosen), (at, count));
        Assert.Equal(EmphasisText.Strip(text), EmphasisText.Strip(after)); // what is projected does not change
        if (!text.Contains(" * ") && !text.StartsWith("*uno-") && !text.StartsWith("*uno dos", StringComparison.Ordinal))
            Assert.DoesNotContain('*', EmphasisText.Strip(after));

        static (string Text, int Start, int Length) Read(string marked)
        {
            if (marked.IndexOf('|') is >= 0 and var caret)
                return (marked.Remove(caret, 1), caret, 0);
            var open = marked.IndexOf('‹');
            var text = marked.Remove(open, 1);
            var close = text.IndexOf('›');
            return (text.Remove(close, 1), open, close - open);
        }
    }

    [Fact]
    public void With_no_second_letter_the_main_one_goes_heavier()
    {
        var look = EmphasisLook.Of(new SlideTheme { FontFamily = "Georgia", TextColor = "#FFFFFF" }, null);

        Assert.Equal("Georgia", look.FontFamily);
        Assert.True(look.Heavier);
        Assert.Equal("#FFFFFF", look.Color);
    }

    [Fact]
    public void The_slide_design_wins_over_the_theme()
    {
        var theme = new SlideTheme { FontFamily = "Segoe UI", EmphasisFontFamily = "Georgia", EmphasisColor = "#FFD700" };

        var fromTheme = EmphasisLook.Of(theme, null);
        var fromSlide = EmphasisLook.Of(theme, new SlideOverride(EmphasisFontFamily: "Impact"));

        Assert.Equal(("Georgia", false, "#FFD700"), (fromTheme.FontFamily, fromTheme.Heavier, fromTheme.Color));
        Assert.Equal("Impact", fromSlide.FontFamily);
        Assert.False(fromSlide.Heavier);
    }

    [Fact]
    public void The_slide_design_keeps_its_second_letter_when_saved()
    {
        var section = new SongSection { Text = "x" };
        section.SetOverride(new SlideOverride(FontSize: 70, EmphasisFontFamily: "Georgia"));

        Assert.Equal("Georgia", section.GetOverride()!.EmphasisFontFamily);
        Assert.False(new SlideOverride(EmphasisFontFamily: "Georgia").IsEmpty);
    }

    [Fact]
    public void The_sermon_card_shows_the_words_without_asterisks()
    {
        Assert.Equal("Cristo vive", SermonSlides.CardText("Cristo *vive*", null));
    }

    [Fact]
    public void A_theme_preset_leaves_no_second_letter_behind()
    {
        var theme = new SlideTheme { EmphasisFontFamily = "Impact", EmphasisColor = "#FF0000" };
        var dressed = ThemePresets.All[0].ApplyTo(theme);

        Assert.Null(dressed.EmphasisFontFamily);
        Assert.Null(dressed.EmphasisColor);
    }
}
