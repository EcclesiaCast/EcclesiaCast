using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Core.Tests.Persistence;
using EcclesiaCast.Data.Persistence;

namespace EcclesiaCast.Core.Tests.Themes;

/// <summary>Tanda R: a background of colour or gradient of its own for the Bible, a song or a sermon.</summary>
public class BackgroundFillTests
{
    [Fact]
    public void A_plain_colour_is_kept_as_its_hex()
    {
        var fill = new BackgroundFill("#0b1a33");

        Assert.Equal("#0B1A33", fill.Format());
        Assert.False(fill.IsGradient);
        Assert.Equal("color", fill.Kind);
        Assert.Equal(fill, BackgroundFill.Parse(fill.Format()));
    }

    [Fact]
    public void A_gradient_keeps_both_colours_and_its_direction()
    {
        var fill = new BackgroundFill("#0B1A33", "#1E3A8A", 45);

        Assert.Equal("#0B1A33;#1E3A8A;45", fill.Format());
        Assert.Equal("degradé", fill.Kind);
        var read = BackgroundFill.Parse(fill.Format())!;
        Assert.Equal("#1E3A8A", read.Color2);
        Assert.Equal(45, read.Angle);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("rojo")]
    [InlineData("#12")]
    [InlineData("#GGGGGG")]
    public void What_is_not_a_colour_reads_as_no_fill(string? text) =>
        Assert.Null(BackgroundFill.Parse(text));

    [Fact]
    public void A_broken_second_colour_leaves_the_first_as_a_plain_colour()
    {
        var read = BackgroundFill.Parse("#112233;nada;90")!;

        Assert.Equal("#112233", read.Color);
        Assert.Null(read.Color2);
    }

    [Fact]
    public void A_missing_direction_runs_top_to_bottom() =>
        Assert.Equal(90, BackgroundFill.Parse("#112233;#445566")!.Angle);

    [Fact]
    public void Short_hex_is_written_out() =>
        Assert.Equal("#AABBCC", BackgroundFill.Normal("#abc"));

    [Fact]
    public void It_wins_over_the_themes_background_without_touching_the_theme()
    {
        var theme = new SlideTheme
        {
            BackgroundColor = "#FF0000",
            BackgroundColor2 = "#00FF00",
            BackgroundImagePath = "C:\\fondo.jpg",
            TransparentBackground = true,
            BackgroundDim = 0.4,
            TextColor = "#FFEE00",
            MaxFontSize = 70,
        };

        var shown = new BackgroundFill("#0B1A33").Over(theme);

        Assert.Equal("#0B1A33", shown.BackgroundColor);
        Assert.Null(shown.BackgroundColor2);
        Assert.Null(shown.BackgroundImagePath);
        Assert.False(shown.TransparentBackground);
        Assert.Equal(0, shown.BackgroundDim);
        // The letters stay as the theme has them.
        Assert.Equal("#FFEE00", shown.TextColor);
        Assert.Equal(70, shown.MaxFontSize);
        // The theme is left as it was.
        Assert.Equal("#FF0000", theme.BackgroundColor);
        Assert.Equal("#00FF00", theme.BackgroundColor2);
        Assert.True(theme.TransparentBackground);
    }

    [Fact]
    public void A_gradient_over_a_theme_brings_its_second_colour_and_direction()
    {
        var shown = new BackgroundFill("#3B1F5C", "#B45309", 0).Over(new SlideTheme());

        Assert.Equal("#3B1F5C", shown.BackgroundColor);
        Assert.Equal("#B45309", shown.BackgroundColor2);
        Assert.Equal(0, shown.BackgroundAngle);
        Assert.Equal("degradé", SongBackgroundText.KindOf(shown));
    }

    [Fact]
    public void Everything_the_picker_offers_is_a_colour()
    {
        Assert.NotEmpty(BackgroundFill.Palette);
        Assert.All(BackgroundFill.Palette, c => Assert.Equal(c.Hex, BackgroundFill.Normal(c.Hex)));
        Assert.Equal(BackgroundFill.Palette.Count, BackgroundFill.Palette.Select(c => c.Hex).Distinct().Count());
        Assert.All(BackgroundFill.SuggestedGradients, g => Assert.True(g.Fill.IsGradient));
    }

    [Theory]
    [InlineData(90, 0)]
    [InlineData(0, 1)]
    [InlineData(180, 1)]
    [InlineData(45, 2)]
    [InlineData(135, 2)]
    public void Each_direction_is_found_again_from_its_angle(double angle, int index)
    {
        Assert.Equal(index, BackgroundFill.DirectionIndex(angle));
        if (index < BackgroundFill.Directions.Count && angle < 135 && angle != 180)
            Assert.Equal(angle, BackgroundFill.Directions[index].Angle);
    }

    [Fact]
    public void The_button_says_colour_or_gradient()
    {
        var plain = SongBackgroundText.WithFill(new BackgroundFill("#000000"), isSermon: false);
        var gradient = SongBackgroundText.WithFill(new BackgroundFill("#000000", "#FFFFFF"), isSermon: true);

        Assert.Equal("🎨 Fondo: color", plain.Label);
        Assert.Contains("esta canción", plain.Hint);
        Assert.Equal("🎨 Fondo: degradé", gradient.Label);
        Assert.Contains("este sermón", gradient.Hint);
        Assert.Equal("🎨 Biblia: degradé", SongBackgroundText.BibleWithFill(new BackgroundFill("#000000", "#FFFFFF")).Label);
    }

    // ── Guardado ─────────────────────────────────────────────────

    private static Song NewSong(string title) => new()
    {
        Title = title,
        Sections = [new SongSection { Order = 0, Label = "Verso", Text = "Letra de " + title }],
    };

    [Fact]
    public void A_song_keeps_its_own_colour_and_can_lose_it()
    {
        using var db = new TempDatabase();
        var repo = new SongRepository(db.Path);
        var song = repo.Save(NewSong("Santo"));

        repo.SetBackgroundFill(song.Id, "#0B1A33;#1E3A8A;90");
        Assert.Equal("#0B1A33;#1E3A8A;90", repo.Get(song.Id)!.BackgroundFill);
        Assert.Equal("#0B1A33;#1E3A8A;90", repo.Search("Santo").Single().BackgroundFill);

        repo.SetBackgroundFill(song.Id, "  ");
        Assert.Null(repo.Get(song.Id)!.BackgroundFill);
    }

    [Fact]
    public void Editing_the_lyrics_does_not_take_the_colour_away()
    {
        using var db = new TempDatabase();
        var repo = new SongRepository(db.Path);
        var song = repo.Save(NewSong("Santo"));
        repo.SetBackgroundFill(song.Id, "#5B1A2B");

        // The copy being edited was loaded before the colour was set.
        song.Sections[0].Text = "Otra letra";
        repo.Save(song);

        Assert.Equal("#5B1A2B", repo.Get(song.Id)!.BackgroundFill);
    }

    [Fact]
    public void A_new_song_can_come_with_its_colour()
    {
        using var db = new TempDatabase();
        var repo = new SongRepository(db.Path);
        var copy = NewSong("Santo (copia)");
        copy.BackgroundFill = "#14532D";

        var saved = repo.Save(copy);

        Assert.Equal("#14532D", repo.Get(saved.Id)!.BackgroundFill);
    }
}
