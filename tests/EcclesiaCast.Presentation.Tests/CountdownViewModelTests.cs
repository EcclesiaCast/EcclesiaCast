using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

public sealed class CountdownViewModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 9, 0, 0, TimeSpan.FromHours(-3));

    private static CountdownViewModel New(bool isRunning = false) =>
        new(CountdownSettings.Default, isRunning, () => Now);

    [Fact]
    public void It_opens_with_what_was_typed_last_time()
    {
        var countdown = new CountdownViewModel(new CountdownSettings(12, "19:00", "Falta", "Ya"), isRunning: true);

        Assert.Equal("12", countdown.Minutes);
        Assert.Equal("19:00", countdown.Clock);
        Assert.Equal("Falta", countdown.Heading);
        Assert.Equal("Ya", countdown.FinishedMessage);
        Assert.True(countdown.IsRunning);
        Assert.True(countdown.ByMinutes);
        Assert.False(countdown.HasError);
        Assert.Null(countdown.Choice);
    }

    [Fact]
    public void Minutes_from_now_with_the_texts_trimmed()
    {
        var countdown = New();
        countdown.Minutes = " 15 ";
        countdown.Heading = "  Empezamos en ";

        Assert.True(countdown.Start());

        var choice = countdown.Choice!;
        Assert.False(choice.Stop);
        Assert.Equal(Now.AddMinutes(15), choice.Countdown!.EndsAt);
        Assert.Equal("Empezamos en", choice.Countdown.Heading);
        Assert.Equal(new CountdownSettings(15, "10:30", "Empezamos en", "¡Bienvenidos!"), choice.Settings);
    }

    [Fact]
    public void It_goes_where_the_tab_chose_and_with_its_style()
    {
        var style = CountdownStyle.Presets[1];
        var saved = CountdownSettings.Default with { Place = CountdownPlace.Stream, Style = style };
        var countdown = new CountdownViewModel(saved, isRunning: false, () => Now);

        Assert.True(countdown.Start());

        Assert.False(countdown.Choice!.Countdown!.OnScreen);
        Assert.Equal(style, countdown.Choice.Countdown.Style);
        Assert.Equal(CountdownPlace.Stream, countdown.Choice.Settings.Place);
    }

    [Fact]
    public void A_time_on_the_clock_remembers_five_minutes_if_the_box_does_not_read()
    {
        var countdown = New();
        countdown.ByClock = true;
        countdown.Minutes = "";
        countdown.Clock = "10:30";

        Assert.True(countdown.Start());

        Assert.Equal(Now.AddMinutes(90), countdown.Choice!.Countdown!.EndsAt);
        Assert.Equal(5, countdown.Choice.Settings.Minutes);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("cinco")]
    public void Without_minutes_it_says_so(string minutes)
    {
        var countdown = New();
        countdown.Minutes = minutes;

        Assert.False(countdown.Start());

        Assert.Equal("Poné cuántos minutos faltan, por ejemplo 5.", countdown.Error);
        Assert.True(countdown.HasError);
        Assert.Null(countdown.Choice);
    }

    [Fact]
    public void A_time_that_does_not_read_says_how_to_write_it()
    {
        var countdown = New();
        countdown.ByClock = true;
        countdown.Clock = "a la tarde";

        Assert.False(countdown.Start());

        Assert.Equal("Escribí la hora como 10:30 o 19:00.", countdown.Error);
    }

    [Fact]
    public void A_preset_goes_back_to_minutes()
    {
        var countdown = New();
        countdown.ByClock = true;

        countdown.UsePreset("30");

        Assert.Equal("30", countdown.Minutes);
        Assert.True(countdown.ByMinutes);
        Assert.False(countdown.ByClock);
    }

    [Fact]
    public void Unchecking_a_way_does_not_choose_the_other()
    {
        var countdown = New();

        countdown.ByClock = false;

        Assert.True(countdown.ByMinutes);
    }

    [Fact]
    public void Stopping_asks_to_stop()
    {
        var countdown = New(isRunning: true);

        countdown.Stop();

        Assert.True(countdown.Choice!.Stop);
        Assert.Null(countdown.Choice.Countdown);
    }

    [Theory]
    [InlineData("7", true)]
    [InlineData("a", false)]
    [InlineData(" ", false)]
    public void The_minutes_box_takes_digits(string typed, bool taken) =>
        Assert.Equal(taken, CountdownViewModel.IsDigits(typed));

    // ── Estilo (28l) ─────────────────────────────────────────────

    private static CountdownStyle Preset(string name) => CountdownStyle.Presets.Single(s => s.Name == name);

    [Fact]
    public void It_opens_with_the_style_saved_last_time_and_the_computers_fonts()
    {
        var saved = CountdownSettings.Default with { Style = Preset("Elegante") };

        var countdown = new CountdownViewModel(saved, false, fonts: new NoFonts());

        Assert.Equal("Elegante", countdown.Style.Name);
        Assert.Equal("Georgia", countdown.HeadingFont);
        Assert.Equal("#FFF8E8", countdown.ClockColor);
        Assert.Equal(["Arial"], countdown.FontNames);
        Assert.Equal(CountdownStyle.Presets, countdown.Presets);
    }

    [Fact]
    public void A_ready_style_replaces_what_was_touched_up()
    {
        var countdown = New();
        countdown.HeadingFont = "Arial";

        countdown.UseStyle(Preset("Moderno"));

        Assert.Equal("Segoe UI", countdown.HeadingFont);
        Assert.True(countdown.Style.Panel);
    }

    [Fact]
    public void A_blank_font_leaves_the_one_there_was()
    {
        var countdown = New();

        countdown.ClockFont = "   ";
        countdown.HeadingFont = "";
        Assert.Equal("Segoe UI", countdown.ClockFont);
        Assert.Equal("Segoe UI", countdown.HeadingFont);

        countdown.ClockFont = " Consolas ";
        Assert.Equal("Consolas", countdown.ClockFont);
    }

    [Fact]
    public void A_colour_picked_goes_to_its_line_and_a_cancelled_one_changes_nothing()
    {
        var picker = new FixedColorPicker("#112233");
        var countdown = new CountdownViewModel(CountdownSettings.Default, false, () => Now, picker);

        countdown.PickHeadingColor();

        Assert.Equal("#112233", countdown.HeadingColor);
        Assert.Equal(CountdownStyle.Classic.ClockColor, countdown.ClockColor);
        Assert.Equal(CountdownStyle.Classic.HeadingColor, picker.AskedWith);

        var cancelled = new CountdownViewModel(CountdownSettings.Default, false, () => Now, new FixedColorPicker(null));
        cancelled.PickClockColor();
        Assert.Equal(CountdownStyle.Classic.ClockColor, cancelled.ClockColor);

        var transparent = new CountdownViewModel(CountdownSettings.Default, false, () => Now, new FixedColorPicker("transparent"));
        transparent.PickClockColor();
        Assert.Equal(CountdownStyle.Classic.ClockColor, transparent.ClockColor);
    }

    [Fact]
    public void The_preview_is_five_minutes_frozen_with_the_words_and_style_as_they_are()
    {
        var countdown = New();
        countdown.Heading = " Falta ";
        countdown.UseStyle(Preset("Grande"));

        var preview = countdown.PreviewCountdown;

        Assert.Equal("Falta", preview.Heading);
        Assert.Equal("Grande", preview.Style.Name);
        Assert.True(preview.IsPaused);
        // Frozen: it reads the same whatever the hour is.
        Assert.Equal("5:00", preview.Format(Now));
        Assert.Equal("5:00", preview.Format(Now.AddHours(7)));
    }

    [Fact]
    public void The_style_travels_with_the_countdown_and_with_what_is_remembered()
    {
        var countdown = New();
        countdown.UseStyle(Preset("Neón"));
        countdown.ClockFont = "Menlo";

        Assert.True(countdown.Start());

        var choice = countdown.Choice!;
        Assert.Equal("Menlo", choice.Countdown!.Style.ClockFont);
        Assert.Equal("Neón", choice.Countdown.Style.Name);
        Assert.Equal(choice.Countdown.Style, choice.Settings.Style);
    }

    [Fact]
    public void A_style_out_of_range_is_brought_back_before_it_is_used()
    {
        var countdown = New();
        countdown.Style = CountdownStyle.Classic with { ClockScale = 40, ClockColor = "no es un color" };

        Assert.True(countdown.Start());

        Assert.Equal(1.4, countdown.Choice!.Countdown!.Style.ClockScale);
        Assert.Equal("#FFFFFF", countdown.Choice.Countdown.Style.ClockColor);
    }
}
