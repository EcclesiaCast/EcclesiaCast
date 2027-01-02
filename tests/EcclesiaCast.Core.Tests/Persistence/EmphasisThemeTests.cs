using EcclesiaCast.Core.Themes;
using EcclesiaCast.Data.Persistence;

namespace EcclesiaCast.Core.Tests.Persistence;

public class EmphasisThemeTests
{
    [Fact]
    public void A_new_theme_has_no_second_letter()
    {
        var theme = new SlideTheme();
        Assert.Null(theme.EmphasisFontFamily);
        Assert.Null(theme.EmphasisColor);
    }

    [Fact]
    public void The_second_letter_and_its_colour_are_saved_with_the_theme()
    {
        using var temp = new TempDatabase();
        var themes = new ThemeRepository(temp.Path);
        var saved = themes.Save(new SlideTheme
        {
            Name = "Canciones",
            EmphasisFontFamily = "Georgia",
            EmphasisColor = "#FFD700",
        });

        var read = themes.Get(saved.Id)!;
        Assert.Equal("Georgia", read.EmphasisFontFamily);
        Assert.Equal("#FFD700", read.EmphasisColor);

        saved.EmphasisFontFamily = null;
        saved.EmphasisColor = null;
        themes.Save(saved);
        Assert.Null(themes.Get(saved.Id)!.EmphasisFontFamily);
        Assert.Null(themes.Get(saved.Id)!.EmphasisColor);
    }

    [Fact]
    public void A_copy_of_the_theme_keeps_the_second_letter()
    {
        var copy = new SlideTheme { EmphasisFontFamily = "Georgia", EmphasisColor = "#FFD700" }.Clone();
        Assert.Equal("Georgia", copy.EmphasisFontFamily);
        Assert.Equal("#FFD700", copy.EmphasisColor);
    }
}
