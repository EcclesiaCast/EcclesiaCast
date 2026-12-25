using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Core.Tests.Songs;

public class SongDesignsTests
{
    /// <summary>«A:1» is a slide with those words and that design; «:9», one with only a picture.</summary>
    private static List<SongSection> Designed(string slides) =>
    [
        .. slides.Split(' ').Select((s, i) => new SongSection
        {
            Order = i, Label = "Verso", Text = s.Split(':')[0],
            StyleJson = $"{{\"BackgroundMediaId\":{s.Split(':')[1]}}}",
        }),
    ];

    [Theory]
    [InlineData("A:1 B:2 C:3", "A|B|C", "A:1 B:2 C:3")]
    [InlineData("A:1 :9 B:2", "A|B", "A:1 :9 B:2")] // a picture alone stays, and takes nobody's place
    [InlineData(":9 A:1 :8", "A2", ":9 A2:1 :8")]
    [InlineData("A:1 :9 B:2", "B", ":9 B:2")]
    [InlineData("A:1 B:2 C:3", "A1|A2|B|C", "A1:1 A2: B:2 C:3")] // split
    [InlineData("A:1 B:2 C:3", "N|A|B|C", "N: A:1 B:2 C:3")]
    [InlineData("A:1 B:2 C:3", "A|C|D", "A:1 C:3 D:")]
    [InlineData("A:1 B:2 C:3", "C|A|B", "C:3 A:1 B:2")]
    [InlineData("A:1 B:2 C:3", "A|X|C", "A:1 X:2 C:3")]
    [InlineData("A:1 B:2", "X|Y", "X:1 Y:2")]
    [InlineData("A:1 B:2 A:3", "A|B|X|A", "A:1 B:2 X: A:3")]
    public void Each_design_stays_with_its_words(string before, string lyrics, string after)
    {
        var sections = SongDesigns.Keep(Designed(before), LyricsParser.Parse(lyrics.Replace("|", "\n\n")));

        Assert.Equal(after, string.Join(' ', sections.Select(s => $"{s.Text}:{s.GetOverride()?.BackgroundMediaId}")));
        Assert.Equal(Enumerable.Range(0, sections.Count), sections.Select(s => s.Order));
    }

    /// <summary>As above with whole lines («_» is a space, «/» a line break) and more than one change at once.</summary>
    [Theory]
    // One taken out and the next one corrected; one added and the next one corrected.
    [InlineData("Cristo_vive:1 Grande_es_tu_fiel_amor:2", "Grande es tu fiel amór, Señor", ":2")]
    [InlineData("Cristo_vive:1 Grande_es_tu_fiel_amor:2", "Cristo vive|Santo, santo|Grande es tu amor", ":1 : :2")]
    // Corrected and moved.
    [InlineData("Cristo_vive:1 Santo_santo:3 Grande_es_tu_fiel_amor:2", "Grande es tu amor|Cristo vive|Santo santo", ":2 :1 :3")]
    // Split: the picture after it stays after both halves. Joined: the first design.
    [InlineData("uno_dos/tres_cuatro:1 :9 cinco_seis:2", "uno dos|tres cuatro|cinco seis", ":1 : :9 :2")]
    [InlineData("uno_dos/tres_cuatro:1 :9 :8", "uno dos|tres cuatro", ":1 : :9 :8")]
    [InlineData("uno_dos:1 tres_cuatro:2 cinco_seis:3", "uno dos\ntres cuatro|cinco seis", ":1 :3")]
    // The same chorus three times, the middle one taken out.
    [InlineData("coro_x:1 estrofa_a:2 coro_x:3 estrofa_b:4 coro_x:5", "coro x|estrofa a|estrofa b|coro x", ":1 :2 :4 :5")]
    public void Designs_follow_their_words_through_several_changes(string before, string lyrics, string after)
    {
        var existing = Designed(before);
        existing.ForEach(s => s.Text = s.Text.Replace('_', ' ').Replace("/", "\r\n"));

        var sections = SongDesigns.Keep(existing, LyricsParser.Parse(lyrics.Replace("|", "\n\n")));

        Assert.Equal(after, string.Join(' ', sections.Select(s => $":{s.GetOverride()?.BackgroundMediaId}")));
    }

    /// <summary>Two paragraphs joined, and only one of them had a design: it is not lost, whichever was longer.</summary>
    [Theory]
    [InlineData("uno dos", 1, "tres cuatro cinco seis", null)]
    [InlineData("uno dos tres cuatro", null, "cinco seis", 1)]
    public void The_only_design_of_two_joined_paragraphs_stays(string first, int? one, string second, int? two)
    {
        var existing = Designed("a:0 b:0");
        (existing[0].Text, existing[1].Text) = (first, second);
        existing[0].SetOverride(new SlideOverride(BackgroundMediaId: one));
        existing[1].SetOverride(new SlideOverride(BackgroundMediaId: two));

        Assert.Equal(1, Assert.Single(SongDesigns.Keep(existing, LyricsParser.Parse($"{first}\n{second}"))).GetOverride()?.BackgroundMediaId);
        // One taken out is not one joined.
        Assert.Null(SongDesigns.Keep(existing, LyricsParser.Parse(one is null ? first : second))[0].GetOverride());
    }

    /// <summary>«Nueva» with words, from the designer: the numbered ones after it go on being numbers.</summary>
    [Theory]
    [InlineData("A|N|B|C", "[Nueva]\nN", "1 Nueva 3 4")]
    [InlineData("X|A|N|B|C", "[Nueva]\nN", "1 2 Nueva 4 5")]
    [InlineData("A|N|B|C", "[Coro]\nN", "1 Coro Coro Coro")] // a name written by hand names what follows, as always
    [InlineData("A|N|B|C", "[Nueva]\nN\n\nM", "1 Nueva Nueva 4 5")]
    public void A_named_slide_does_not_name_the_numbered_ones_after_it(string lyrics, string named, string labels)
    {
        var existing = Designed("A:1 N:2 B:3 C:4");
        foreach (var (section, label) in existing.Zip(["1", "Nueva", "2", "3"]))
            section.Label = label;
        Assert.Equal("A\n\n[Nueva]\nN\n\nB\n\nC", LyricsParser.ToTaggedText(existing));

        var kept = SongDesigns.Keep(existing, LyricsParser.Parse(lyrics.Replace("|", "\n\n").Replace("N", named)));

        Assert.Equal(labels, string.Join(' ', kept.Select(s => s.Label)));
    }

    [Fact]
    public void Saving_without_changes_changes_nothing()
    {
        var song = Designed("A:1 :9 B:2 :8 :7 A:3");
        for (var i = 0; i < song.Count; i++)
            song[i].Label = song[i].Text.Length == 0 ? "Nueva" : "123456"[i].ToString();

        // The numbers count the slides with words, once.
        var once = Save(song);
        var twice = Save(once);

        Assert.Equal("1:A:1 Nueva::9 2:B:2 Nueva::8 Nueva::7 3:A:3", Written(once));
        Assert.Equal(Written(once), Written(twice));

        static List<SongSection> Save(List<SongSection> s) => SongDesigns.Keep(s, LyricsParser.Parse(LyricsParser.ToTaggedText(s)));
        static string Written(List<SongSection> s) =>
            string.Join(' ', s.Select(x => $"{x.Label}:{x.Text}:{x.GetOverride()?.BackgroundMediaId}"));
    }

    [Fact]
    public void A_song_of_pictures_alone_has_no_lyrics_and_keeps_them()
    {
        var song = Designed(":9 :8");

        Assert.Equal(string.Empty, LyricsParser.ToTaggedText(song));
        Assert.Equal(2, SongDesigns.Keep(song, []).Count);
    }
}
