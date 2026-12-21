using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Core.Tests.Songs;

public class SongExtraSlidesTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("0", false)]
    [InlineData("1", true)]
    public void Both_slides_start_off_and_only_one_turns_them_on(string? stored, bool on)
    {
        Assert.Equal(on, SongExtraSlides.IsOn(stored));
    }

    [Fact]
    public void A_stored_setting_reads_back_the_same()
    {
        Assert.True(SongExtraSlides.IsOn(SongExtraSlides.Store(true)));
        Assert.False(SongExtraSlides.IsOn(SongExtraSlides.Store(false)));
    }

    [Fact]
    public void The_title_slide_has_the_title_and_the_artist_under_it()
    {
        var song = new Song { Title = "Cuán grande es Él", Artist = "  Stuart Hine " };

        Assert.Equal("Cuán grande es Él\nStuart Hine", SongExtraSlides.TitleText(song));
    }

    [Fact]
    public void Without_an_artist_the_title_slide_has_only_the_title()
    {
        Assert.Equal("Sublime gracia", SongExtraSlides.TitleText(new Song { Title = "Sublime gracia", Artist = " " }));
    }

    [Fact]
    public void A_song_without_title_or_artist_has_no_title_slide()
    {
        Assert.Null(SongExtraSlides.TitleText(new Song()));
        Assert.Equal("Marcos Witt", SongExtraSlides.TitleText(new Song { Artist = "Marcos Witt" }));
    }

    [Fact]
    public void Sermons_get_neither_slide()
    {
        var sermon = new Song { Title = "La gracia", Artist = "Pastor", IsSermon = true };

        Assert.Null(SongExtraSlides.TitleText(sermon));
        Assert.False(SongExtraSlides.HasEnd(sermon));
        Assert.True(SongExtraSlides.HasEnd(new Song { Title = "x" }));
        Assert.False(SongExtraSlides.HasEnd(null));
    }

    [Theory]
    // Title card (0), blocks 7 and 8, end card (0): every card gap moves one block less.
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    [InlineData(4, 2)]
    public void A_gap_in_the_grid_skips_the_title_and_end_cards(int cardGap, int blockGap)
    {
        int[] cards = [0, 7, 8, 0];

        Assert.Equal(blockGap, SlidePlaces.BlockGap(cards, cardGap));
    }

    [Theory]
    // Block 7 cut in two cards, then block 8.
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    public void A_gap_between_the_pieces_of_a_long_block_falls_after_that_block(int cardGap, int blockGap)
    {
        int[] cards = [7, 7, 8];

        Assert.Equal(blockGap, SlidePlaces.BlockGap(cards, cardGap));
    }

    [Fact]
    public void Without_extra_or_cut_cards_the_gap_is_the_same()
    {
        int[] cards = [3, 4, 5];

        for (var gap = 0; gap <= cards.Length; gap++)
            Assert.Equal(gap, SlidePlaces.BlockGap(cards, gap));
    }
}
