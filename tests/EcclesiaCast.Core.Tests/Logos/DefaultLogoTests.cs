using EcclesiaCast.Core.Logos;
using EcclesiaCast.Core.Media;

namespace EcclesiaCast.Core.Tests.Logos;

/// <summary>Tanda Q de la 1.6.1: every installation brings the EcclesiaCast logo, once.</summary>
public class DefaultLogoTests
{
    private const string Picture = @"C:\datos\logos\logo-ecclesiacast.png";

    private static Logo Text(int order = 0) => new()
    {
        Id = 1, Name = "Reunión general", Kind = LogoKind.Text, Text = "Bienvenidos", Order = order,
    };

    private static Logo Image(int order = 0) => new()
    {
        Id = 2, Name = "Iglesia", Kind = LogoKind.Image, Path = @"C:\fotos\iglesia.png", Order = order,
    };

    [Fact]
    public void A_new_installation_gets_it()
    {
        Assert.True(DefaultLogo.ShouldAdd(null, []));
    }

    [Fact]
    public void An_update_with_only_the_starter_text_logo_gets_it()
    {
        Assert.True(DefaultLogo.ShouldAdd(null, [Text()]));
    }

    [Fact]
    public void A_church_with_its_own_picture_or_video_logo_does_not()
    {
        var video = new Logo { Kind = LogoKind.Video, Path = @"C:\videos\intro.mp4" };

        Assert.False(DefaultLogo.ShouldAdd(null, [Text(), Image()]));
        Assert.False(DefaultLogo.ShouldAdd(null, [video]));
    }

    [Fact]
    public void Once_offered_it_never_comes_back_even_if_deleted()
    {
        Assert.False(DefaultLogo.ShouldAdd("1", []));
        Assert.False(DefaultLogo.ShouldAdd("1", [Text()]));
    }

    [Fact]
    public void A_picture_logo_without_a_file_does_not_count_as_one()
    {
        var empty = new Logo { Kind = LogoKind.Image, Path = " " };

        Assert.True(DefaultLogo.ShouldAdd(null, [empty]));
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
    public void It_goes_first_in_the_list()
    {
        var logo = DefaultLogo.Create(Picture, [Text(order: 0), Image(order: 3)]);

        Assert.Equal(-1, logo.Order);
    }
}
