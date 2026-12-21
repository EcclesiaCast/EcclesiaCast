using EcclesiaCast.Core.Remote;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

[Collection("ViewModels")]
public sealed class BroadcastStyleViewModelTests : IDisposable
{
    private readonly ViewModelWorld _world = new();
    private readonly BroadcastStyles _before = BroadcastStyleSettings.Current;
    private readonly BroadcastTransitions _beforeTransitions = BroadcastTransitionSettings.Current;

    public BroadcastStyleViewModelTests()
    {
        BroadcastStyleSettings.Load(_world.Settings);
        BroadcastTransitionSettings.Load(_world.Settings);
    }

    public void Dispose()
    {
        BroadcastStyleSettings.Preview(_before);
        BroadcastTransitionSettings.Set(_beforeTransitions, _world.Settings);
        _world.Dispose();
    }

    private readonly OneFile _dialogs = new();
    private readonly OpenedUrls _shell = new();

    private BroadcastStyleViewModel New(string? pickedColor = "#ABCDEF", IRemoteAccess? stream = null) =>
        new(_world.Settings, new FixedColorPicker(pickedColor), new NoFonts(), _dialogs, _shell, stream);

    /// <summary>The file dialog: answers <see cref="Path"/> and writes down what it was asked.</summary>
    private sealed class OneFile : IDialogs
    {
        public string? Path { get; set; }

        public List<OpenFileRequest> Asked { get; } = [];

        public string? OpenFile(OpenFileRequest request)
        {
            Asked.Add(request);
            return Path;
        }

        public IReadOnlyList<string>? OpenFiles(OpenFileRequest request) => throw new NotSupportedException();

        public string? SaveFile(SaveFileRequest request) => throw new NotSupportedException();

        public string? PickFolder(string title) => throw new NotSupportedException();
    }

    private sealed class OpenedUrls : IShell
    {
        public List<string> Urls { get; } = [];

        public void OpenUrl(string url) => Urls.Add(url);

        public void OpenFolder(string folder) => throw new NotSupportedException();

        public void ShowInFolder(string file) => throw new NotSupportedException();
    }

    [Fact]
    public void The_fonts_are_the_installed_ones_plus_the_one_a_layer_uses_if_missing()
    {
        var vm = New();
        Assert.Equal(["Arial"], vm.Fonts);

        vm.Edit(vm.Current with { FontFamily = "Montserrat" });
        Assert.True(vm.ListCurrentFont());
        Assert.False(vm.ListCurrentFont());
        Assert.Equal(["Montserrat", "Arial"], vm.Fonts);
    }

    [Fact]
    public void The_readout_says_the_numbers_and_which_rows_show()
    {
        var vm = New();
        vm.Edit(vm.Current with
        {
            FontSize = 61.7, PlateOpacity = 40, EdgeGradient = false, Box = BroadcastBox.Gradient, BoxAngle = 90,
            BoxBorderWidth = 0, Background = BroadcastBackground.File, BackgroundFile = @"C:\fondos\luz.mp4",
            FollowProjector = true,
        });

        var shown = vm.Readout();

        Assert.Equal("61", shown.Size);
        Assert.Equal("40 %", shown.Opacity);
        Assert.False(shown.EdgeGradientEnabled);
        Assert.Equal("90°", shown.BoxAngle);
        Assert.True(shown.ShowsBoxOptions);
        Assert.True(shown.ShowsBoxAngle);
        Assert.False(shown.ShowsBoxBorderColor);
        Assert.False(shown.ControlsEnabled);
        Assert.False(shown.ShowsBackgroundColor);
        Assert.True(shown.ShowsBackgroundFile);
        Assert.Equal("luz.mp4", shown.BackgroundFileName);
        Assert.True(vm.OpensBoxPanel);
    }

    [Fact]
    public void A_layer_without_a_file_reads_ninguno_and_keeps_the_box_panel_closed()
    {
        var vm = New();

        Assert.Equal("Ninguno", vm.Readout().BackgroundFileName);
        Assert.False(vm.Readout().ShowsBoxOptions);
        Assert.False(vm.OpensBoxPanel);
        Assert.Equal("▸  Configuración extra del recuadro", BroadcastStyleViewModel.BoxToggleText(false));
        Assert.Equal("▾  Configuración extra del recuadro", BroadcastStyleViewModel.BoxToggleText(true));
    }

    [Fact]
    public void Choosing_a_file_background_without_a_file_asks_for_one()
    {
        var vm = New();
        _dialogs.Path = @"C:\fondos\cruz.png";

        Assert.False(vm.Edit(vm.Current with { Background = BroadcastBackground.File }, fileChosen: true));

        var asked = Assert.Single(_dialogs.Asked);
        Assert.Equal("Fondo de la transmisión", asked.Title);
        var filter = Assert.Single(asked.Filters);
        Assert.Equal("Imágenes y videos", filter.Name);
        Assert.Equal(["*.jpg", "*.jpeg", "*.png", "*.gif", "*.webp", "*.bmp", "*.mp4", "*.m4v", "*.webm", "*.mov"],
            filter.Patterns);
        Assert.Equal(BroadcastBackground.File, vm.Current.Background);
        Assert.Equal(@"C:\fondos\cruz.png", vm.Current.BackgroundFile);
    }

    [Fact]
    public void Cancelling_the_file_puts_the_background_back_to_transparent()
    {
        var vm = New();

        Assert.True(vm.Edit(vm.Current with { Background = BroadcastBackground.File }, fileChosen: true));

        Assert.Single(_dialogs.Asked);
        Assert.Equal(BroadcastBackground.None, vm.Current.Background);
    }

    [Fact]
    public void A_layer_that_already_has_a_file_does_not_ask_again()
    {
        var vm = New();
        vm.SetBackgroundFile(@"C:\fondos\luz.mp4");

        Assert.False(vm.Edit(vm.Current with { Background = BroadcastBackground.File }, fileChosen: true));
        Assert.False(vm.Edit(vm.Current with { Background = BroadcastBackground.File }));

        Assert.Empty(_dialogs.Asked);
    }

    [Fact]
    public void Each_layer_has_its_own_sample_text()
    {
        var vm = New();
        Assert.Equal("JUAN 3:16 · RV1909", vm.Sample().Label);
        vm.Channel = OutputChannel.Songs;
        Assert.Equal(("Santo, santo, santo, Señor omnipotente", "CORO"), vm.Sample());
        vm.Channel = OutputChannel.Announcements;
        Assert.Equal(("Reunión de jóvenes · Sábado 19 h", string.Empty), vm.Sample());
    }

    [Fact]
    public void The_preview_paints_the_sample_with_the_style_and_where_its_file_is()
    {
        var vm = New();
        vm.SetBackgroundFile(@"C:\fondos\luz.mp4");

        var script = vm.PreviewScript(_ => "https://fondo.ecclesiacast.local/luz.mp4");

        Assert.StartsWith("paint(", script);
        Assert.EndsWith(");", script);
        var json = System.Text.Json.Nodes.JsonNode.Parse(script["paint(".Length..^2])!;
        Assert.Equal("JUAN 3:16 · RV1909", (string?)json["label"]);
        Assert.Equal("Segoe UI", (string?)json["fontFamily"]);
        Assert.Equal("file", (string?)json["style"]!["background"]);
        Assert.Equal("luz.mp4", (string?)json["style"]!["backgroundFile"]);
        Assert.Equal("https://fondo.ecclesiacast.local/luz.mp4", (string?)json["style"]!["backgroundUrl"]);
    }

    [Fact]
    public void A_layer_that_follows_the_projector_sends_no_style()
    {
        var vm = New();
        vm.Edit(vm.Current with { FollowProjector = true });

        var json = System.Text.Json.Nodes.JsonNode.Parse(vm.PreviewScript(_ => null)["paint(".Length..^2])!;

        Assert.Null(json["style"]);
    }

    [Fact]
    public void With_the_stream_on_the_browser_opens_the_page_of_the_open_layer()
    {
        var vm = New(stream: new FakeRemoteAccess());
        vm.Channel = OutputChannel.Songs;

        Assert.True(vm.CanOpenInBrowser);
        Assert.Equal(BroadcastStyleViewModel.BrowserNote, vm.PreviewNote);
        vm.OpenInBrowser();

        Assert.Equal([new FakeRemoteAccess().BroadcastAddressFor(OutputChannel.Songs)], _shell.Urls);
    }

    [Fact]
    public void With_the_stream_off_it_says_how_to_turn_it_on()
    {
        var vm = New();

        Assert.False(vm.CanOpenInBrowser);
        Assert.Contains("Salida para OBS o vMix", vm.PreviewNote);
        vm.OpenInBrowser();

        Assert.Empty(_shell.Urls);
    }

    [Fact]
    public void Starts_on_the_bible_layer_with_what_is_saved()
    {
        var vm = New();

        Assert.Equal(OutputChannel.Bible, vm.Channel);
        Assert.Equal(BroadcastStyle.Default(OutputChannel.Bible), vm.Current);
    }

    [Fact]
    public void Each_layer_keeps_its_own_draft()
    {
        var vm = New();
        vm.Edit(vm.Current with { FontSize = 70 });
        vm.Channel = OutputChannel.Songs;
        Assert.Equal(BroadcastStyle.Default(OutputChannel.Songs).FontSize, vm.Current.FontSize);

        vm.Channel = OutputChannel.Bible;
        Assert.Equal(70, vm.Current.FontSize);
    }

    [Fact]
    public void Edit_clamps_the_numbers()
    {
        var vm = New();
        vm.Edit(vm.Current with { PlateOpacity = 500, WidthPercent = 1 });

        Assert.Equal(100, vm.Current.PlateOpacity);
        Assert.Equal(BroadcastStyle.MinWidthPercent, vm.Current.WidthPercent);
    }

    [Fact]
    public void Nothing_is_written_until_Save()
    {
        var vm = New();
        vm.Edit(vm.Current with { FontSize = 70 });

        Assert.Null(_world.Settings.Get(BroadcastStyles.SettingKey(OutputChannel.Bible)));
        Assert.Equal(BroadcastStyle.Default(OutputChannel.Bible), BroadcastStyleSettings.Current.Bible);
    }

    [Fact]
    public void Save_writes_only_the_layers_that_changed_and_applies_them()
    {
        var vm = New();
        vm.Channel = OutputChannel.Songs;
        vm.Edit(vm.Current with { FontSize = 66 });
        var changed = 0;
        BroadcastStyleSettings.Changed += Count;
        try
        {
            vm.Save();
        }
        finally
        {
            BroadcastStyleSettings.Changed -= Count;
        }

        Assert.Equal(1, changed);
        Assert.Null(_world.Settings.Get(BroadcastStyles.SettingKey(OutputChannel.Bible)));
        Assert.Null(_world.Settings.Get(BroadcastStyles.SettingKey(OutputChannel.Announcements)));
        Assert.Equal(66, BroadcastStyles.Load(_world.Settings).Songs.FontSize);
        Assert.Equal(66, BroadcastStyleSettings.Current.Songs.FontSize);

        void Count(object? s, EventArgs e) => changed++;
    }

    [Fact]
    public void Closing_without_saving_puts_the_stream_back_on_what_was_saved()
    {
        var vm = New();
        BroadcastStyleSettings.Preview(BroadcastStyleSettings.Current.With(
            OutputChannel.Bible, BroadcastStyle.Default(OutputChannel.Bible) with { FontSize = 99 }));

        vm.Closed();

        Assert.Equal(BroadcastStyle.Default(OutputChannel.Bible), BroadcastStyleSettings.Current.Bible);
    }

    [Fact]
    public void Closing_after_saving_leaves_the_stream_alone()
    {
        var vm = New();
        vm.Edit(vm.Current with { FontSize = 70 });
        vm.Save();

        vm.Closed();

        Assert.Equal(70, BroadcastStyleSettings.Current.Bible.FontSize);
    }

    [Fact]
    public void A_preset_is_applied_over_the_open_layer()
    {
        var vm = New();
        var preset = BroadcastPresets.All[1];

        vm.ApplyPreset(preset);

        Assert.True(preset.Matches(vm.Current));
    }

    [Fact]
    public void Defaults_bring_back_the_factory_design_of_the_open_layer_only()
    {
        var vm = New();
        vm.Edit(vm.Current with { FontSize = 70 });
        vm.Channel = OutputChannel.Songs;
        vm.Edit(vm.Current with { FontSize = 71 });

        vm.ResetToDefaults();

        Assert.Equal(BroadcastStyle.Default(OutputChannel.Songs), vm.Current);
        vm.Channel = OutputChannel.Bible;
        Assert.Equal(70, vm.Current.FontSize);
    }

    [Fact]
    public void A_picked_colour_goes_into_the_colour_that_was_asked_for()
    {
        var vm = New("#ABCDEF");

        Assert.True(vm.PickColor("Accent"));
        Assert.Equal("#ABCDEF", vm.Current.AccentColor);
        Assert.True(vm.PickColor("BoxBorder"));
        Assert.Equal("#ABCDEF", vm.Current.BoxBorderColor);
        Assert.True(vm.PickColor("Anything else"));
        Assert.Equal("#ABCDEF", vm.Current.BackgroundColor);
    }

    [Fact]
    public void Cancelling_the_colour_picker_changes_nothing()
    {
        var vm = New(pickedColor: null);
        var before = vm.Current;

        Assert.False(vm.PickColor("Text"));
        Assert.Equal(before, vm.Current);
    }

    [Fact]
    public void A_file_turns_the_background_to_a_file_and_clearing_makes_it_transparent()
    {
        var vm = New();

        vm.SetBackgroundFile(@"C:\fondos\luz.mp4");
        Assert.Equal(BroadcastBackground.File, vm.Current.Background);
        Assert.Equal(@"C:\fondos\luz.mp4", vm.Current.BackgroundFile);

        vm.ClearBackground();
        Assert.Equal(BroadcastBackground.None, vm.Current.Background);
    }

    // ── Sermons and transitions (1.6) ────────────────────────────

    [Fact]
    public void The_sermons_layer_has_its_own_style_sample_and_is_saved()
    {
        var vm = New();
        vm.Channel = OutputChannel.Sermons;
        Assert.Equal(BroadcastStyle.Default(OutputChannel.Sermons), vm.Current);
        Assert.Equal("PUNTO 1", vm.Sample().Label);
        Assert.Equal("PUNTO 2", vm.NextSample().Label);

        vm.Edit(vm.Current with { FontSize = 64 });
        vm.Save();

        Assert.Equal(64, BroadcastStyles.Load(_world.Settings).Sermons.FontSize);
        Assert.Equal(64, BroadcastStyleSettings.Current.Sermons.FontSize);
        Assert.Null(_world.Settings.Get(BroadcastStyles.SettingKey(OutputChannel.Songs)));
    }

    [Fact]
    public void Each_layer_has_a_next_text_to_show_the_change()
    {
        var vm = New();
        foreach (var layer in BroadcastStyles.Layers)
        {
            vm.Channel = layer;
            Assert.NotEqual(vm.Sample().Main, vm.NextSample().Main);
        }
    }

    [Fact]
    public void The_transitions_start_with_what_is_saved_and_name_the_effects_in_order()
    {
        var vm = New();

        Assert.Equal(BroadcastTransitions.Default, vm.Transitions);
        Assert.Equal(BroadcastLayerTransitions.Default, vm.CurrentMoves);
        Assert.Equal(
            [BroadcastTextEffect.Fade, BroadcastTextEffect.Rise, BroadcastTextEffect.Slide,
                BroadcastTextEffect.Zoom, BroadcastTextEffect.Cut],
            BroadcastStyleViewModel.Effects.Select(e => e.Effect));
        Assert.Equal("Corte (sin movimiento)", BroadcastStyleViewModel.Effects[^1].Name);
    }

    [Fact]
    public void Editing_the_moves_goes_to_the_open_layer_only_and_is_clamped()
    {
        var vm = New();
        vm.Channel = OutputChannel.Announcements;

        vm.EditTransitions(
            new(BroadcastTextEffect.Rise, 0.6), new(BroadcastTextEffect.Fade, 99), new(BroadcastTextEffect.Cut, 0.3),
            mediaSeconds: 1.5, overlaySeconds: -4);

        Assert.Equal(BroadcastTextEffect.Rise, vm.CurrentMoves.Enter.Effect);
        Assert.Equal(BroadcastTransitions.MaxSeconds, vm.CurrentMoves.Change.Seconds);
        Assert.Equal(1.5, vm.Transitions.MediaSeconds);
        Assert.Equal(0, vm.Transitions.OverlaySeconds);
        vm.Channel = OutputChannel.Bible;
        Assert.Equal(BroadcastLayerTransitions.Default, vm.CurrentMoves);
    }

    [Fact]
    public void The_sermons_move_as_the_songs_do()
    {
        var vm = New();
        vm.Channel = OutputChannel.Sermons;
        vm.ApplyTransitionPreset(BroadcastTransitionPresets.All[2]);

        vm.Channel = OutputChannel.Songs;

        Assert.True(vm.WearsTransitions(BroadcastTransitionPresets.All[2]));
        Assert.Contains("Los sermones usan estas mismas transiciones", vm.TransitionsReadout().Hint);
        vm.Channel = OutputChannel.Sermons;
        Assert.Contains("igual que las canciones", vm.TransitionsReadout().Hint);
    }

    [Fact]
    public void A_ready_made_set_is_marked_until_it_is_touched_up()
    {
        var vm = New();
        var preset = BroadcastTransitionPresets.All[3];

        vm.ApplyTransitionPreset(preset);
        Assert.True(vm.WearsTransitions(preset));
        Assert.False(vm.WearsTransitions(BroadcastTransitionPresets.All[0]));

        var moves = vm.CurrentMoves;
        vm.EditTransitions(moves.Enter with { Seconds = 1.1 }, moves.Change, moves.Exit, 0, 0);
        Assert.All(BroadcastTransitionPresets.All, p => Assert.False(vm.WearsTransitions(p)));
    }

    [Fact]
    public void A_cut_leaves_its_seconds_out_of_the_way_and_only_the_announcements_show_the_fades()
    {
        var vm = New();
        vm.ApplyTransitionPreset(BroadcastTransitionPresets.All[^1]);

        var shown = vm.TransitionsReadout();

        Assert.False(shown.EnterSecondsEnabled);
        Assert.False(shown.ChangeSecondsEnabled);
        Assert.False(shown.ExitSecondsEnabled);
        Assert.False(shown.ShowsAnnouncementsTimes);
        Assert.Contains("canción a un versículo", shown.Hint);

        vm.Channel = OutputChannel.Announcements;
        Assert.True(vm.TransitionsReadout().ShowsAnnouncementsTimes);
        Assert.True(vm.TransitionsReadout().EnterSecondsEnabled);
        Assert.Contains("texto rápido", vm.TransitionsReadout().Hint);
    }

    [Fact]
    public void Resetting_the_transitions_keeps_the_fades_unless_it_is_the_announcements()
    {
        var vm = New();
        var moves = new BroadcastLayerTransitions(
            new(BroadcastTextEffect.Zoom, 1), new(BroadcastTextEffect.Zoom, 1), new(BroadcastTextEffect.Zoom, 1));
        vm.EditTransitions(moves.Enter, moves.Change, moves.Exit, 2, 3);

        vm.ResetTransitions();
        Assert.Equal(BroadcastLayerTransitions.Default, vm.CurrentMoves);
        Assert.Equal((2, 3), (vm.Transitions.MediaSeconds, vm.Transitions.OverlaySeconds));

        vm.Channel = OutputChannel.Announcements;
        vm.ResetTransitions();
        Assert.Equal((0, 0), (vm.Transitions.MediaSeconds, vm.Transitions.OverlaySeconds));
    }

    [Fact]
    public void Transitions_are_written_only_on_Save_and_only_when_they_changed()
    {
        var vm = New();
        vm.Save();
        Assert.Null(_world.Settings.Get(BroadcastTransitions.SettingKey));

        var again = New();
        again.ApplyTransitionPreset(BroadcastTransitionPresets.All[1]);
        Assert.Null(_world.Settings.Get(BroadcastTransitions.SettingKey));
        Assert.Equal(BroadcastTransitions.Default, BroadcastTransitionSettings.Current);

        again.Save();

        Assert.Equal(again.Transitions.Clamp(), BroadcastTransitions.Parse(_world.Settings.Get(BroadcastTransitions.SettingKey)));
        Assert.Equal(again.Transitions.Clamp(), BroadcastTransitionSettings.Current);
    }

    [Fact]
    public void Closing_without_saving_leaves_the_saved_transitions_as_they_were()
    {
        var vm = New();
        vm.ApplyTransitionPreset(BroadcastTransitionPresets.All[1]);

        vm.Closed();

        Assert.Equal(BroadcastTransitions.Default, BroadcastTransitionSettings.Current);
        Assert.Null(_world.Settings.Get(BroadcastTransitions.SettingKey));
    }

    [Fact]
    public void See_how_it_looks_takes_the_words_away_brings_them_in_changes_them_and_takes_them_away_again()
    {
        var vm = New();
        vm.Channel = OutputChannel.Songs;
        vm.EditTransitions(
            new(BroadcastTextEffect.Rise, 0.5), new(BroadcastTextEffect.Fade, 0.4), new(BroadcastTextEffect.Cut, 2), 0, 0);

        var steps = vm.DemoSteps();

        Assert.Equal(5, steps.Count);
        Assert.Equal(string.Empty, steps[0].Main);
        Assert.Equal(500, steps[0].WaitMs); // a cut waits for nothing
        Assert.Equal(vm.Sample(), (steps[1].Main, steps[1].Label));
        Assert.Equal(1800, steps[1].WaitMs);
        Assert.Equal(vm.NextSample(), (steps[2].Main, steps[2].Label));
        Assert.Equal(1700, steps[2].WaitMs);
        Assert.Equal(string.Empty, steps[3].Main);
        Assert.Equal(600, steps[3].WaitMs);
        Assert.Equal((vm.Sample().Main, 0), (steps[4].Main, steps[4].WaitMs));
    }
}
