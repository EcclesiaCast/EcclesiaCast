using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Core.Tests.Songs;

public class ChordParserTests
{
    [Theory]
    [InlineData("A", true)]
    [InlineData("AMaj7", true)]
    [InlineData("C#m7", true)]
    [InlineData("D/F#", true)]
    [InlineData("Csus4", true)]
    [InlineData("Coro", false)]
    [InlineData("Pre-Coro", false)]
    public void Recognizes_only_chord_markers(string value, bool expected) =>
        Assert.Equal(expected, ChordParser.IsChord(value));

    [Fact]
    public void Public_text_removes_chords_and_crd_details_but_keeps_structure()
    {
        const string chart =
            """
            [Coro]
            [C]{crd}C#-D{/crd}Dios es [G]bueno
            {crd}E-G{/crd}[Am]Siempre fiel
            """;

        Assert.Equal(
            """
            [Coro]
            Dios es bueno
            Siempre fiel
            """,
            ChordParser.ToPublicText(chart));
    }

    [Fact]
    public void Parses_chords_positions_and_details()
    {
        var chart = ChordParser.Parse("[C]{crd}C#-D{/crd}Dios es [G]bueno");

        var line = Assert.Single(chart.Lines);
        Assert.Equal("Dios es bueno", line.Text);
        Assert.Equal(2, line.Chords.Count);

        Assert.Equal("C", line.Chords[0].Chord);
        Assert.Equal(0, line.Chords[0].Position);
        Assert.Equal("C#-D", line.Chords[0].Detail);
        Assert.False(line.Chords[0].DetailBefore);

        Assert.Equal("G", line.Chords[1].Chord);
        Assert.Equal(8, line.Chords[1].Position);
        Assert.Null(line.Chords[1].Detail);
    }

    [Fact]
    public void Transposes_chords_slash_basses_and_crd_notes()
    {
        var transposed = ChordParser.Transpose(
            "[Am7/G]{crd}C#-D{/crd}Dios [D/F#]bueno",
            2);

        Assert.Equal(
            "[Bm7/A]{crd}D#-E{/crd}Dios [E/G#]bueno",
            transposed);
    }

    [Fact]
    public void Transpose_keeps_the_original_accidental_style()
    {
        Assert.Equal("Db", ChordTransposer.Transpose("Bb", 3));
        Assert.Equal("C#", ChordTransposer.Transpose("A", 4));
    }
}
