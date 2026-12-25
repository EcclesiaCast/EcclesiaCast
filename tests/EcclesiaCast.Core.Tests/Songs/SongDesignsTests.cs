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
}
