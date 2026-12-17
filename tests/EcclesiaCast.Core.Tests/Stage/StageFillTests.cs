using EcclesiaCast.Core.Stage;

namespace EcclesiaCast.Core.Tests.Stage;

public class StageFillTests
{
    [Fact]
    public void A_layout_saved_before_fills_loads_with_no_fill()
    {
        // JSON as the previous version wrote it: no fill fields at all.
        const string old = """
            [{"name":"Cantantes","boxes":[{"id":"a1","kind":"LiveText","x":60,"y":100,"width":1800,"height":640,
            "fontSize":120,"color":"#FFFFFF","align":"Center","bold":true,"text":"","borderWidth":3,"borderColor":"#4A5266"}]}]
            """;

        var box = Assert.Single(Assert.Single(StageLayoutStore.Parse(old)).Boxes);

        Assert.Equal(StageFill.None, box.Fill);
        Assert.Empty(box.FillColors);
        Assert.Null(StageContrast.Ratio(box));
        Assert.False(StageContrast.IsHardToRead(box));
        Assert.Equal(3, box.BorderWidth);
    }

    [Fact]
    public void The_factory_layouts_have_no_fill()
    {
        foreach (var layout in StageLayoutStore.Defaults())
            Assert.All(layout.Boxes, b => Assert.Equal(StageFill.None, b.Fill));
    }

    [Fact]
    public void A_fill_survives_a_trip_through_json()
    {
        var original = new StageLayout
        {
            Boxes =
            [
                new StageBox { Fill = StageFill.Gradient, FillColor = "#112233", FillColor2 = "#445566", FillOpacity = 0.6 },
            ],
        };

        var box = Assert.Single(Assert.Single(StageLayoutStore.Parse(StageLayoutStore.Serialize([original]))).Boxes);

        Assert.Equal(StageFill.Gradient, box.Fill);
        Assert.Equal(["#112233", "#445566"], box.FillColors);
        Assert.Equal(0.6, box.FillOpacity, 3);
    }

    [Fact]
    public void Damaged_fill_values_are_pulled_back()
    {
        const string json = """
            [{"name":"x","boxes":[{"fill":"Solid","fillColor":"","fillColor2":" ","fillOpacity":7}]}]
            """;

        var box = Assert.Single(Assert.Single(StageLayoutStore.Parse(json)).Boxes);

        Assert.Equal(StageBox.DefaultFillColor, box.FillColor);
        Assert.Equal(StageBox.DefaultFillColor2, box.FillColor2);
        Assert.Equal(1, box.FillOpacity);
    }

    [Fact]
    public void The_border_fill_takes_the_border_colour_and_needs_a_border()
    {
        var box = new StageBox { Fill = StageFill.Border, BorderColor = "#AA0000" };
        Assert.Empty(box.FillColors);

        box.BorderWidth = 4;
        Assert.Equal(["#AA0000"], box.FillColors);
    }

    [Fact]
    public void White_letters_on_a_white_fill_are_flagged_and_the_fix_is_black()
    {
        var box = new StageBox { Color = "#FFFFFF", Fill = StageFill.Solid, FillColor = "#FFFFFF" };

        Assert.True(StageContrast.IsHardToRead(box));
        Assert.Equal("#000000", StageContrast.SuggestedText(box));
    }

    [Fact]
    public void White_letters_on_a_dark_fill_are_fine()
    {
        var box = new StageBox { Color = "#FFFFFF", Fill = StageFill.Solid, FillColor = "#1B2436" };

        Assert.False(StageContrast.IsHardToRead(box));
        Assert.Null(StageContrast.SuggestedText(box));
    }

    [Fact]
    public void A_translucent_light_fill_over_the_black_stage_still_reads()
    {
        // 20 % white over black is a dark grey: white letters stay readable.
        var box = new StageBox { Color = "#FFFFFF", Fill = StageFill.Solid, FillColor = "#FFFFFF", FillOpacity = 0.2 };

        Assert.False(StageContrast.IsHardToRead(box));
    }

    [Fact]
    public void A_gradient_is_judged_by_its_worse_end()
    {
        var box = new StageBox
        {
            Color = "#FFFFFF", Fill = StageFill.Gradient, FillColor = "#000000", FillColor2 = "#FFFFFF",
        };

        Assert.True(StageContrast.IsHardToRead(box));
    }

    [Fact]
    public void Letters_the_same_colour_as_the_border_fill_are_flagged()
    {
        var box = new StageBox { Color = "#4A5266", BorderWidth = 3, BorderColor = "#4A5266", Fill = StageFill.Border };

        Assert.True(StageContrast.IsHardToRead(box));
    }

    [Fact]
    public void Big_letters_ask_for_less_contrast_than_small_ones()
    {
        var big = new StageBox { FontSize = 120 };
        var small = new StageBox { FontSize = 24 };

        Assert.True(StageContrast.Required(big) < StageContrast.Required(small));
    }

    [Fact]
    public void The_mirror_has_no_letters_to_check()
    {
        var box = new StageBox { Kind = StageBoxKind.Mirror, Color = "#FFFFFF", Fill = StageFill.Solid, FillColor = "#FFFFFF" };

        Assert.Null(StageContrast.Ratio(box));
    }
}
