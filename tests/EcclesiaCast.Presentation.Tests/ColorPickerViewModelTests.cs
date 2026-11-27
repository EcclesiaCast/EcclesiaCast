using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Ui;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

public sealed class ColorPickerViewModelTests
{
    private sealed class MemorySettings : ISettingsStore
    {
        private readonly Dictionary<string, string> _values = [];

        public string? Get(string key) => _values.GetValueOrDefault(key);

        public void Set(string key, string value) => _values[key] = value;
    }

    /// <summary>A reader of six-digit codes and one name, as the toolkits read them.</summary>
    private static (byte R, byte G, byte B)? Read(string text)
    {
        if (string.Equals(text, "red", StringComparison.OrdinalIgnoreCase))
            return (255, 0, 0);
        if (RecentColors.Normalize(text) is not { } hex)
            return null;
        return (Convert.ToByte(hex[1..3], 16), Convert.ToByte(hex[3..5], 16), Convert.ToByte(hex[5..7], 16));
    }

    private static ColorPickerViewModel Make(string? current, MemorySettings? settings = null, bool transparent = false) =>
        new(settings, Read, current, transparent);

    [Fact]
    public void The_palette_is_six_rows_of_tones_and_one_of_greys()
    {
        var palette = ColorPickerViewModel.Palette;

        Assert.Equal(70, palette.Count);
        Assert.Equal("#FFBFBF", palette[0]);   // the lightest red
        Assert.Equal("#660000", palette[50]);  // the darkest red
        Assert.Equal("#FFFFFF", palette[60]);  // the greys start white
        Assert.Equal("#000000", palette[69]);
    }

    [Theory]
    [InlineData("#2f63c9", "#2F63C9")]
    [InlineData("red", "#FF0000")]
    [InlineData("no es un color", "#FFFFFF")]
    [InlineData(null, "#FFFFFF")]
    [InlineData("TRANSPARENT", "#FFFFFF")]
    public void It_opens_on_the_current_colour_or_on_white(string? current, string shown)
    {
        var picker = Make(current);

        Assert.Equal(shown, picker.Hex);
        Assert.Equal(shown, picker.Result);
    }

    [Fact]
    public void The_sliders_say_the_colour()
    {
        var picker = Make("#2F63C9");

        Assert.Equal(219, (int)picker.Hue);
        Assert.Equal(76, (int)picker.Saturation);
        Assert.Equal(78, (int)picker.Lightness);
    }

    [Fact]
    public void Writing_a_colour_changes_it_and_half_a_code_is_left_alone()
    {
        var picker = Make("#000000");
        var painted = 0;
        picker.Changed += () => painted++;

        picker.Type("#12");
        Assert.Equal("#000000", picker.Hex);
        Assert.Equal(0, painted);

        picker.Type("  #123456 ");
        Assert.Equal("#123456", picker.Hex);
        Assert.Equal(1, painted);
    }

    [Fact]
    public void A_fine_slider_keeps_the_sliders_where_they_were_left()
    {
        var picker = Make("#FFFFFF");

        // With no intensity every hue is the same grey: the hue must not jump back to 0.
        picker.Adjust(200, 0, 50);

        Assert.Equal("#808080", picker.Hex);
        Assert.Equal(200, picker.Hue);
        Assert.Equal("#808080", picker.Result);
    }

    [Fact]
    public void A_swatch_and_the_dropper_move_the_sliders()
    {
        var picker = Make("#FFFFFF");

        picker.Choose("#FF0000");
        Assert.Equal(100, picker.Saturation);

        picker.Choose(0, 255, 0);
        Assert.Equal("#00FF00", picker.Hex);
        Assert.Equal(120, picker.Hue);
    }

    [Fact]
    public void Accepting_remembers_the_colour_first()
    {
        var settings = new MemorySettings();
        settings.Set(RecentColors.SettingKey, "#111111,#222222");
        var picker = Make("#222222", settings);
        Assert.Equal(["#111111", "#222222"], picker.RecentlyUsed);

        picker.Accept(" #222222 ");

        Assert.Equal("#222222", picker.Result);
        Assert.Equal("#222222,#111111", settings.Get(RecentColors.SettingKey));
    }

    [Fact]
    public void What_is_not_a_colour_is_answered_as_written_and_not_remembered()
    {
        var settings = new MemorySettings();
        var picker = Make("#222222", settings);

        picker.Accept("#12");

        Assert.Equal("#12", picker.Result);
        Assert.Equal(string.Empty, settings.Get(RecentColors.SettingKey) ?? string.Empty);
    }

    [Fact]
    public void Transparent_is_its_own_answer_and_is_not_remembered()
    {
        var settings = new MemorySettings();
        var picker = Make("#222222", settings, transparent: true);

        Assert.True(picker.AllowTransparent);
        picker.PickTransparent();

        Assert.Equal(ColorPickerViewModel.Transparent, picker.Result);
        Assert.Null(settings.Get(RecentColors.SettingKey));
    }
}
