using EcclesiaCast.Core.Logos;
using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Core.Tests.Logos;

/// <summary>
/// Tanda Q de la 1.6.1, rule changed in tanda S: every installation gets the
/// EcclesiaCast logo once, last in the list, without changing the chosen logo.
/// </summary>
public class DefaultLogoTests
{
    private const string Picture = @"C:\datos\logos\logo-ecclesiacast.png";

    private static Logo Text(int id = 1, int order = 0) => new()
    {
        Id = id, Name = "Reunión general", Kind = LogoKind.Text, Text = "Bienvenidos", Order = order,
    };

    private static Logo Image(int id = 2, int order = 0) => new()
    {
        Id = id, Name = "Jóvenes", Kind = LogoKind.Image, Path = @"C:\fotos\jovenes.png", Order = order,
    };

    [Fact]
    public void A_new_installation_gets_it()
    {
        Assert.True(DefaultLogo.ShouldAdd(null, pictureAlreadyCopied: false));
    }

    [Fact]
    public void A_church_with_its_own_logos_gets_it_too()
    {
        // The old rule left it out here and still wrote its mark: that mark
        // is a different key, so it does not stop it now.
        Assert.NotEqual(DefaultLogo.OldOfferedKey, DefaultLogo.OfferedKey);
        Assert.True(DefaultLogo.ShouldAdd(null, pictureAlreadyCopied: false));
    }

    [Fact]
    public void Once_added_it_never_comes_back_even_if_deleted()
    {
        Assert.False(DefaultLogo.ShouldAdd("1", pictureAlreadyCopied: false));
        Assert.False(DefaultLogo.ShouldAdd("1", pictureAlreadyCopied: true));
    }

    [Fact]
    public void One_that_got_it_with_the_old_rule_does_not_get_it_twice()
    {
        // The old rule copied the picture only when it added the logo; the
        // file stays even if the logo was deleted afterwards.
        Assert.False(DefaultLogo.ShouldAdd(null, pictureAlreadyCopied: true));
    }

    [Fact]
    public void It_is_a_picture_logo_fitted_to_the_screen()
    {
        var logo = DefaultLogo.Create(Picture, []);

        Assert.Equal("EcclesiaCast", logo.Name);
        Assert.Equal(LogoKind.Image, logo.Kind);
        Assert.Equal(Picture, logo.Path);
        Assert.Equal(MediaScaling.Fit, logo.Scaling);
        Assert.True(logo.CanBeBackground);
        Assert.Equal(0, logo.Order);
    }

    [Fact]
    public void It_goes_last_in_the_list()
    {
        var logo = DefaultLogo.Create(Picture, [Text(order: 0), Image(order: 3)]);

        Assert.Equal(4, logo.Order);
    }

    [Fact]
    public void It_does_not_replace_the_chosen_logo()
    {
        Assert.False(DefaultLogo.ShouldSelect(2, [Text(), Image()]));
    }

    [Fact]
    public void It_is_chosen_when_none_was()
    {
        Assert.True(DefaultLogo.ShouldSelect(null, [Text(), Image()]));
        Assert.True(DefaultLogo.ShouldSelect(null, []));
    }

    [Fact]
    public void It_is_chosen_when_the_chosen_logo_no_longer_exists()
    {
        Assert.True(DefaultLogo.ShouldSelect(9, [Text(), Image()]));
    }
}
