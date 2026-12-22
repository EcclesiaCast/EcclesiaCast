using EcclesiaCast.Core.Media;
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

    // ── Al llegar a cero y dónde sale (28l) ──────────────────────

    private static MediaItem Media(int id, string name, MediaType type) =>
        new() { Id = id, Name = name, Type = type, Path = $"/{name}" };

    private static IReadOnlyList<(string Tab, bool TabOnTop, IReadOnlyList<(MediaItem Media, bool OnTop)> Items)> Library() =>
    [
        ("Fondos", false, [(Media(1, "olas", MediaType.Image), false), (Media(2, "nubes", MediaType.Video), true)]),
        ("Anuncios", true, [(Media(3, "bautismo", MediaType.Video), false)]),
        ("Vacía", false, []),
        ("", false, [(Media(4, "suelta", MediaType.Image), false)]),
    ];

    private static CountdownViewModel WithLibrary(CountdownSettings? settings = null) =>
        new(settings ?? CountdownSettings.Default, false, () => Now, backgrounds: Library());

    [Fact]
    public void It_opens_with_the_place_and_the_action_at_zero_saved_last_time()
    {
        var saved = CountdownSettings.Default with
        {
            Place = CountdownPlace.Stream,
            EndAction = CountdownEndAction.Video,
            EndMedia = Media(3, "bautismo", MediaType.Video),
        };

        var countdown = new CountdownViewModel(saved, false);

        Assert.True(countdown.PlaceStream);
        Assert.False(countdown.PlaceBoth);
        Assert.False(countdown.PlaceScreen);
        Assert.Equal(CountdownEndAction.Video, countdown.SelectedEnd.Action);
        Assert.True(countdown.NeedsEndMedia);
        Assert.Equal("La cuenta se detiene y sale «bautismo» a pantalla completa.", countdown.EndMediaText);
    }

    [Fact]
    public void The_list_of_actions_at_zero_has_every_action_with_its_name()
    {
        Assert.Equal(Enum.GetValues<CountdownEndAction>(), CountdownViewModel.EndChoices.Select(c => c.Action));
        Assert.All(CountdownViewModel.EndChoices, c => Assert.Equal(CountdownEnd.Name(c.Action), c.Text));
    }

    [Theory]
    [InlineData(CountdownEndAction.Nothing, "Queda el mensaje de cierre en la pantalla hasta que detengas la cuenta.")]
    [InlineData(CountdownEndAction.Logo, "La cuenta se detiene y sale el logo.")]
    [InlineData(CountdownEndAction.Black, "La cuenta se detiene y la pantalla queda en negro.")]
    [InlineData(CountdownEndAction.Video, "Todavía no elegiste cuál: apretá «Elegir…». Sin eso no pasa nada al llegar a cero.")]
    public void Each_action_says_in_a_sentence_what_will_happen(CountdownEndAction action, string sentence)
    {
        var countdown = New();
        countdown.EndAction = action;

        Assert.Equal(sentence, countdown.EndMediaText);
    }

    [Fact]
    public void An_action_that_needs_a_picture_or_video_asks_for_one_once_and_not_when_it_has_it()
    {
        var countdown = WithLibrary();
        var asked = 0;
        countdown.ChooseEndRequested += (_, _) => asked++;

        countdown.EndAction = CountdownEndAction.Logo;
        Assert.Equal(0, asked);

        countdown.EndAction = CountdownEndAction.Announcement;
        Assert.Equal(1, asked);

        countdown.EndMedia = Media(1, "olas", MediaType.Image);
        countdown.EndAction = CountdownEndAction.Background;
        Assert.Equal(1, asked);
        Assert.Equal("La cuenta se detiene y se pone de fondo «olas».", countdown.EndMediaText);
    }

    [Fact]
    public void A_picture_chosen_does_not_do_as_a_video()
    {
        var countdown = WithLibrary();
        countdown.EndAction = CountdownEndAction.Announcement;
        countdown.EndMedia = Media(1, "olas", MediaType.Image);

        countdown.EndAction = CountdownEndAction.Video;

        Assert.Null(countdown.EndMedia);
    }

    [Fact]
    public void The_list_of_the_video_has_only_videos_and_the_others_have_pictures_and_videos()
    {
        var countdown = WithLibrary();

        countdown.EndAction = CountdownEndAction.Video;
        var videos = countdown.EndMenu();
        Assert.Equal(["Fondos", "Anuncios"], videos.Select(r => r.Header));
        Assert.Equal(["nubes"], videos[0].Rows!.Select(r => r.Header));
        Assert.Equal(["bautismo"], videos[1].Rows!.Select(r => r.Header));

        countdown.EndAction = CountdownEndAction.Announcement;
        var both = countdown.EndMenu();
        // A folder with nothing to offer is left out, one without name is told apart, and what goes on top keeps its mark.
        Assert.Equal(["Fondos", "Anuncios", "(sin carpeta)"], both.Select(r => r.Header));
        Assert.Equal(["olas", "nubes"], both[0].Rows!.Select(r => r.Header));
        Assert.True(both[1].OnTop);
        Assert.True(both[0].Rows![1].OnTop);
        Assert.False(both[0].Rows![0].OnTop);
    }

    [Fact]
    public void A_folder_lists_no_more_than_sixty()
    {
        var many = Enumerable.Range(1, 90).Select(i => (Media(i, $"m{i}", MediaType.Image), false)).ToList();
        var countdown = new CountdownViewModel(CountdownSettings.Default, false,
            backgrounds: [("Fondos", false, many)]);
        countdown.EndAction = CountdownEndAction.Background;

        Assert.Equal(60, countdown.EndMenu()[0].Rows!.Count);
    }

    [Fact]
    public void With_nothing_in_the_library_the_list_says_so()
    {
        var countdown = New();
        countdown.EndAction = CountdownEndAction.Logo;

        var rows = countdown.EndMenu();

        Assert.Single(rows);
        Assert.False(rows[0].IsEnabled);
        Assert.Equal("No hay nada de este tipo en la biblioteca todavía", rows[0].Header);
    }

    [Fact]
    public void Picking_a_row_chooses_that_media_for_the_end()
    {
        var countdown = WithLibrary();
        countdown.EndAction = CountdownEndAction.Announcement;

        countdown.EndMenu()[1].Rows![0].Click!();

        Assert.Equal("bautismo", countdown.EndMedia!.Name);
        Assert.Equal("La cuenta se detiene y sale «bautismo» a pantalla completa.", countdown.EndMediaText);
    }

    [Fact]
    public void The_place_the_action_and_its_media_travel_with_the_countdown_and_the_settings()
    {
        var countdown = WithLibrary();
        countdown.PlaceStream = true;
        countdown.EndAction = CountdownEndAction.Background;
        countdown.EndMedia = Media(1, "olas", MediaType.Image);

        Assert.True(countdown.Start());

        var choice = countdown.Choice!;
        Assert.False(choice.Countdown!.OnScreen);
        Assert.Equal(CountdownPlace.Stream, choice.Settings.Place);
        Assert.Equal(CountdownEndAction.Background, choice.Settings.EndAction);
        Assert.Equal("olas", choice.Settings.EndMedia!.Name);
    }

    [Fact]
    public void The_three_places_are_one_choice()
    {
        var countdown = New();

        countdown.PlaceBoth = true;
        Assert.Equal(CountdownPlace.Both, countdown.Place);
        Assert.False(countdown.PlaceScreen);

        countdown.PlaceScreen = true;
        Assert.False(countdown.PlaceBoth);
        Assert.True(countdown.Place.OnScreen());

        // Unticking one does nothing: the other one's tick is what changes it.
        countdown.PlaceScreen = false;
        Assert.Equal(CountdownPlace.Screen, countdown.Place);
    }

    // ── Fondo propio (28l) ───────────────────────────────────────

    [Fact]
    public void It_opens_with_the_background_saved_last_time()
    {
        var saved = CountdownSettings.Default with
        {
            Backdrop = CountdownBackdrop.Library,
            BackdropMedia = Media(1, "olas", MediaType.Image),
            StreamBackdrop = true,
            Place = CountdownPlace.Both,
        };

        var countdown = new CountdownViewModel(saved, false);

        Assert.True(countdown.BackdropLibrary);
        Assert.False(countdown.BackdropCurrent);
        Assert.Equal("De la biblioteca: olas", countdown.BackdropText);
        Assert.True(countdown.StreamBackdrop);
        Assert.True(countdown.StreamBackdropEnabled);
        Assert.Equal(string.Empty, countdown.BackdropNote);
    }

    [Fact]
    public void A_library_background_that_is_gone_goes_back_to_the_one_on_the_screen()
    {
        var saved = CountdownSettings.Default with { Backdrop = CountdownBackdrop.Library, BackdropMedia = null };

        var countdown = new CountdownViewModel(saved, false);

        Assert.True(countdown.BackdropCurrent);
        Assert.Equal("Uno de la biblioteca", countdown.BackdropText);
        Assert.Equal("Fondo: el que esté puesto", countdown.BackdropNote);
    }

    [Fact]
    public void The_note_of_the_corner_says_the_logo_or_the_one_on_the_screen()
    {
        var countdown = New();
        Assert.Equal("Fondo: el que esté puesto", countdown.BackdropNote);

        countdown.BackdropLogo = true;
        Assert.Equal("Fondo: el logo", countdown.BackdropNote);
        Assert.False(countdown.BackdropCurrent);
    }

    [Fact]
    public void The_stream_box_only_means_something_when_it_goes_to_the_stream()
    {
        var countdown = New();
        Assert.False(countdown.StreamBackdropEnabled);

        countdown.PlaceStream = true;
        Assert.True(countdown.StreamBackdropEnabled);

        countdown.PlaceBoth = true;
        Assert.True(countdown.StreamBackdropEnabled);

        countdown.PlaceScreen = true;
        Assert.False(countdown.StreamBackdropEnabled);
    }

    [Fact]
    public void Choosing_the_library_without_one_asks_for_the_list_and_a_row_picks_it()
    {
        var countdown = WithLibrary();
        var asked = 0;
        countdown.ChooseBackdropRequested += (_, _) => asked++;

        countdown.BackdropLibrary = true;
        Assert.Equal(1, asked);

        var rows = countdown.BackdropMenu();
        // Every folder, with pictures and videos.
        Assert.Equal(["Fondos", "Anuncios", "(sin carpeta)"], rows.Select(r => r.Header));
        rows[0].Rows![0].Click!();

        Assert.Equal("olas", countdown.BackdropMedia!.Name);
        Assert.True(countdown.BackdropLibrary);
        Assert.Equal("De la biblioteca: olas", countdown.BackdropText);
        // With one chosen, choosing the radio again does not ask.
        countdown.BackdropCurrent = true;
        countdown.BackdropLibrary = true;
        Assert.Equal(1, asked);
    }

    [Fact]
    public void Closing_the_list_without_choosing_goes_back_to_the_one_on_the_screen()
    {
        var countdown = WithLibrary();
        countdown.BackdropLibrary = true;
        _ = countdown.BackdropMenu();

        countdown.BackdropMenuClosed();

        Assert.True(countdown.BackdropCurrent);
        Assert.Null(countdown.BackdropMedia);
    }

    [Fact]
    public void Closing_the_list_after_choosing_keeps_the_choice()
    {
        var countdown = WithLibrary();
        countdown.BackdropLibrary = true;
        countdown.BackdropMenu()[0].Rows![1].Click!();

        countdown.BackdropMenuClosed();

        Assert.True(countdown.BackdropLibrary);
        Assert.Equal("nubes", countdown.BackdropMedia!.Name);
    }

    [Fact]
    public void The_background_and_the_stream_box_travel_with_what_is_remembered()
    {
        var countdown = WithLibrary();
        countdown.PlaceBoth = true;
        countdown.StreamBackdrop = true;
        countdown.BackdropLibrary = true;
        countdown.BackdropMenu()[0].Rows![0].Click!();

        Assert.True(countdown.Start());

        var settings = countdown.Choice!.Settings;
        Assert.Equal(CountdownBackdrop.Library, settings.Backdrop);
        Assert.Equal("olas", settings.BackdropMedia!.Name);
        Assert.True(settings.StreamBackdrop);
    }

    [Fact]
    public void A_library_choice_without_a_picture_is_remembered_as_the_one_on_the_screen()
    {
        var countdown = New();
        countdown.BackdropLibrary = true;

        Assert.True(countdown.Start());

        Assert.Equal(CountdownBackdrop.Current, countdown.Choice!.Settings.Backdrop);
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
