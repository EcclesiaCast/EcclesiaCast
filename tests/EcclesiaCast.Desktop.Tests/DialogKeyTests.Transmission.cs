using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Avalonia.Input;
using Avalonia.Threading;
using EcclesiaCast.Core.Remote;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using EcclesiaCast.ScreenSamples;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>The keys of the phone and stream windows (batch 18), as in WPF.</summary>
public sealed partial class DialogKeyTests
{
    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("AddressBox")]
    [InlineData("DoneButton")]
    public void The_phone_control_enter_closes(string? focused)
    {
        var (window, _, kept) = RemoteSample.Make();
        var closed = Open(window);
        if (focused is not null)
            FocusOn(Named<Control>(window, focused));

        Hit(window, PhysicalKey.Enter);

        Assert.True(closed());
        Assert.False(window.StopRequested);
        Assert.Empty(kept);
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("AddressBox")]
    [InlineData("ChangePinButton")]
    public void The_phone_control_escape_does_nothing_as_in_wpf(string? focused)
    {
        var (window, _, _) = RemoteSample.Make();
        var closed = Open(window);
        if (focused is not null)
            FocusOn(Named<Control>(window, focused));

        Hit(window, PhysicalKey.Escape);

        Assert.False(closed());
        window.Close();
    }

    [AvaloniaFact]
    public void Enter_on_stop_turns_the_phone_control_off()
    {
        var (window, _, _) = RemoteSample.Make();
        var closed = Open(window);
        FocusOn(Named<Button>(window, "StopButton"));

        Hit(window, PhysicalKey.Enter);

        Assert.True(closed());
        Assert.True(window.StopRequested);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Changing_the_phone_pin_asks_and_shows_the_new_one(bool yes)
    {
        var (window, access, kept) = RemoteSample.Make();
        var closed = Open(window);
        FocusOn(Named<Button>(window, "ChangePinButton"));

        using var notices = new AnsweringNotices(yes);
        Hit(window, PhysicalKey.Enter);

        Assert.Equal(["Cambiar el PIN del celular"], notices.Titles);
        Assert.False(closed());
        Assert.Equal(yes ? ["5930"] : [], kept);
        Assert.Equal(yes ? "5930" : "4821", access.Pin);
        Assert.Equal(yes ? "5930" : "4821", Named<TextBlock>(window, "PinText").Text);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(null, PhysicalKey.Enter)]
    [InlineData("BroadcastBox", PhysicalKey.Enter)]
    [InlineData("DoneButton", PhysicalKey.Enter)]
    [InlineData(null, PhysicalKey.Escape)]
    [InlineData("BroadcastBox", PhysicalKey.Escape)]
    [InlineData("CopyBibleButton", PhysicalKey.Escape)]
    public void The_obs_output_enter_and_escape_close(string? focused, PhysicalKey key)
    {
        var (window, _, clipboard, kept, styles) = BroadcastSample.Make();
        var closed = Open(window);
        if (focused is not null)
            FocusOn(Named<Control>(window, focused));

        Hit(window, key);

        Assert.True(closed());
        Assert.Empty(clipboard.Copied);
        Assert.Empty(kept);
        Assert.Equal(0, styles());
    }

    [AvaloniaFact]
    public void Enter_on_a_button_of_the_obs_output_presses_it()
    {
        var (window, _, clipboard, _, styles) = BroadcastSample.Make();
        var closed = Open(window);

        FocusOn(Named<Button>(window, "CopyButton"));
        Hit(window, PhysicalKey.Enter);
        FocusOn(Named<Button>(window, "CopyBibleButton"));
        Hit(window, PhysicalKey.Enter);
        FocusOn(Named<Button>(window, "EditStylesButton"));
        Hit(window, PhysicalKey.Enter);

        Assert.False(closed());
        Assert.Equal(["http://localhost:8090/salida?pin=7315", "http://localhost:8090/salida/biblia?pin=7315"],
            clipboard.Copied);
        Assert.Equal("✓ Copiada. Pegala en un «Browser Source» nuevo de OBS.",
            Named<TextBlock>(window, "ChannelCopied").Text);
        Assert.Equal(1, styles());
        window.Close();
    }

    [AvaloniaFact]
    public void A_layer_the_obs_output_could_not_copy_says_so()
    {
        var (window, _, _, _, _) = BroadcastSample.Make(clipboardFails: true);
        Open(window);
        FocusOn(Named<Button>(window, "CopyBibleButton"));

        Hit(window, PhysicalKey.Enter);

        Assert.Equal("No se pudo copiar ahora: probá de nuevo.", Named<TextBlock>(window, "ChannelCopied").Text);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Changing_the_obs_pin_asks_and_shows_the_new_addresses(bool yes)
    {
        var (window, _, _, kept, _) = BroadcastSample.Make();
        var closed = Open(window);
        FocusOn(Named<Button>(window, "ChangeObsPinButton"));

        using var notices = new AnsweringNotices(yes);
        Hit(window, PhysicalKey.Enter);

        Assert.Equal(["Cambiar el PIN de OBS"], notices.Titles);
        Assert.False(closed());
        Assert.Equal(yes ? ["2648"] : [], kept);
        Assert.Equal(yes ? "http://localhost:8090/salida?pin=2648" : "http://localhost:8090/salida?pin=7315",
            Named<TextBox>(window, "BroadcastBox").Text);
        window.Close();
    }

    /// <summary>Enter saves from every kind of control, as WPF's «Guardar» (IsDefault) does.</summary>
    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("FollowCheck")]
    [InlineData("PosTop")]
    [InlineData("TabSongs")]
    [InlineData("FontCombo")]
    [InlineData("SizeSlider")]
    [InlineData("SaveButton")]
    public void The_styles_enter_saves_and_closes(string? focused)
    {
        using var sample = new StylesSample();
        var (window, _) = sample.Make();
        var closed = Open(window);
        Named<Slider>(window, "SizeSlider").Value = 70;
        if (focused is not null)
            FocusOn(Named<Control>(window, focused));

        Hit(window, PhysicalKey.Enter);

        Assert.True(closed());
        Assert.Equal(70, BroadcastStyles.Load(sample.Settings).Bible.FontSize);
        Assert.Equal(70, BroadcastStyleSettings.Current.Bible.FontSize);
    }

    /// <summary>The ready templates are built in the code (PresetPanel); Enter on one saves, as on any option.</summary>
    [AvaloniaFact]
    public void The_styles_enter_on_a_ready_template_saves_and_closes()
    {
        using var sample = new StylesSample();
        var (window, viewModel) = sample.Make();
        var closed = Open(window);
        Named<Slider>(window, "SizeSlider").Value = 70;
        var template = Named<UniformGrid>(window, "PresetPanel").Children.OfType<RadioButton>().First();
        FocusOn(template);

        Hit(window, PhysicalKey.Enter);

        Assert.True(closed());
        Assert.Equal(70, BroadcastStyles.Load(sample.Settings).Bible.FontSize);
        Assert.Equal(70, viewModel.Current.FontSize);
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("FollowCheck")]
    [InlineData("PlGlass")]
    [InlineData("TabSongs")]
    [InlineData("FontCombo")]
    [InlineData("SizeSlider")]
    [InlineData("SaveButton")]
    public void The_styles_escape_closes_without_saving(string? focused)
    {
        using var sample = new StylesSample();
        var (window, _) = sample.Make();
        var closed = Open(window);
        Named<Slider>(window, "SizeSlider").Value = 70;
        if (focused is not null)
            FocusOn(Named<Control>(window, focused));

        Hit(window, PhysicalKey.Escape);

        Assert.True(closed());
        Assert.Null(sample.Settings.Get(BroadcastStyles.SettingKey(OutputChannel.Bible)));
        Assert.Equal(BroadcastStyle.Default(OutputChannel.Bible), BroadcastStyleSettings.Current.Bible);
    }

    [AvaloniaFact]
    public void Enter_on_cancel_closes_the_styles_without_saving()
    {
        using var sample = new StylesSample();
        var (window, _) = sample.Make();
        var closed = Open(window);
        Named<Slider>(window, "SizeSlider").Value = 70;
        FocusOn(Named<Button>(window, "CancelButton"));

        Hit(window, PhysicalKey.Enter);

        Assert.True(closed());
        Assert.Null(sample.Settings.Get(BroadcastStyles.SettingKey(OutputChannel.Bible)));
    }

    [AvaloniaFact]
    public void With_the_stream_on_the_browser_shows_the_open_layer()
    {
        using var sample = new StylesSample();
        var (window, _) = sample.Make();
        var closed = Open(window);
        Named<RadioButton>(window, "TabSongs").IsChecked = true;
        FocusOn(Named<Button>(window, "BrowserButton"));

        Hit(window, PhysicalKey.Enter);

        Assert.False(closed());
        Assert.Equal([BroadcastSamples.BroadcastAddressFor(OutputChannel.Songs)], sample.Shell.Opened);
        Assert.Equal(BroadcastStyleViewModel.BrowserNote, Named<TextBlock>(window, "PreviewNote").Text);
        window.Close();
    }

    [AvaloniaFact]
    public void With_the_stream_off_it_says_how_to_turn_it_on()
    {
        using var sample = new StylesSample();
        var (window, _) = sample.Make(streamOn: false);
        Open(window);

        Assert.False(Named<Button>(window, "BrowserButton").IsVisible);
        Assert.Equal(BroadcastStyleViewModel.StreamOffNote, Named<TextBlock>(window, "PreviewNote").Text);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("/fondos/cruz.png")]
    public void Choosing_a_picture_background_asks_for_the_file(string? file)
    {
        using var sample = new StylesSample { File = file };
        var (window, viewModel) = sample.Make();
        Open(window);

        Named<RadioButton>(window, "BgFile").IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(file is null ? "None" : "File", viewModel.Current.Background.ToString());
        Assert.Equal(file is null, Named<RadioButton>(window, "BgNone").IsChecked);
        Assert.Equal(file is not null, Named<Control>(window, "BgFileRow").IsVisible);
        if (file is not null)
            Assert.Equal("cruz.png", Named<TextBlock>(window, "BgFileName").Text);
        window.Close();
    }

    [AvaloniaFact]
    public void Each_layer_tab_shows_its_own_style()
    {
        using var sample = new StylesSample();
        var (window, viewModel) = sample.Make();
        Open(window);
        Named<Slider>(window, "SizeSlider").Value = 70;

        Named<RadioButton>(window, "TabSongs").IsChecked = true;
        Assert.Equal(OutputChannel.Songs, viewModel.Channel);
        Assert.Equal(BroadcastStyle.Default(OutputChannel.Songs).FontSize, Named<Slider>(window, "SizeSlider").Value);

        Named<RadioButton>(window, "TabBible").IsChecked = true;
        Assert.Equal(70, Named<Slider>(window, "SizeSlider").Value);
        Assert.Equal("70", Named<TextBlock>(window, "SizeText").Text);
        window.Close();
    }

    [AvaloniaFact]
    public void Following_the_projector_turns_the_rest_off()
    {
        using var sample = new StylesSample();
        var (window, _) = sample.Make();
        Open(window);

        Named<CheckBox>(window, "FollowCheck").IsChecked = true;

        Assert.False(Named<Control>(window, "Controls").IsEnabled);
        Assert.Equal(0.4, Named<Control>(window, "Controls").Opacity);
        window.Close();
    }

    [AvaloniaFact]
    public void The_sermons_tab_has_its_own_style_and_is_saved()
    {
        using var sample = new StylesSample();
        var (window, viewModel) = sample.Make();
        Open(window);

        Named<RadioButton>(window, "TabSermons").IsChecked = true;
        Assert.Equal(OutputChannel.Sermons, viewModel.Channel);
        Assert.Equal(BroadcastStyle.Default(OutputChannel.Sermons).FontSize, Named<Slider>(window, "SizeSlider").Value);
        Named<Slider>(window, "SizeSlider").Value = 64;
        Named<Button>(window, "SaveButton").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));

        Assert.Equal(64, BroadcastStyles.Load(sample.Settings).Sermons.FontSize);
        Assert.Null(sample.Settings.Get(BroadcastStyles.SettingKey(OutputChannel.Bible)));
    }

    [AvaloniaFact]
    public void The_transitions_part_shows_instead_of_the_format_and_follows_the_layer()
    {
        using var sample = new StylesSample();
        var (window, _) = sample.Make();
        Open(window);
        Assert.True(Named<Control>(window, "FormatPart").IsVisible);
        Assert.False(Named<Control>(window, "TransitionsPart").IsVisible);

        Named<RadioButton>(window, "PartTransitions").IsChecked = true;

        Assert.False(Named<Control>(window, "FormatPart").IsVisible);
        Assert.True(Named<Control>(window, "TransitionsPart").IsVisible);
        Assert.False(Named<Control>(window, "AnnouncementsTimes").IsVisible);
        Assert.Contains("canción a un versículo", Named<TextBlock>(window, "TransitionsHint").Text);

        Named<RadioButton>(window, "TabSermons").IsChecked = true;
        Assert.Contains("igual que las canciones", Named<TextBlock>(window, "TransitionsHint").Text);
        Named<RadioButton>(window, "TabAnnouncements").IsChecked = true;
        Assert.True(Named<Control>(window, "AnnouncementsTimes").IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void A_ready_made_set_fills_the_moves_is_marked_and_a_cut_dims_its_seconds()
    {
        using var sample = new StylesSample();
        var (window, viewModel) = sample.Make();
        Open(window);
        var panel = Named<UniformGrid>(window, "TransitionPresetPanel");
        Assert.Equal(BroadcastTransitionPresets.All.Count, panel.Children.Count);

        var elegant = panel.Children.OfType<RadioButton>().First(b => (string)b.Content! == "Elegante");
        elegant.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));

        Assert.True(elegant.IsChecked);
        Assert.Equal(BroadcastTextEffect.Rise, viewModel.CurrentMoves.Enter.Effect);
        Assert.Equal("Subir", ((ComboBoxItem)Named<ComboBox>(window, "EnterEffect").SelectedItem!).Content);
        Assert.Equal(0.7, Named<Controls.NumericField>(window, "EnterSeconds").Value);

        Named<ComboBox>(window, "EnterEffect").SelectedIndex = 4; // Corte
        Assert.Equal(BroadcastTextEffect.Cut, viewModel.CurrentMoves.Enter.Effect);
        Assert.False(Named<Controls.NumericField>(window, "EnterSeconds").IsEnabled);
        Assert.True(Named<Controls.NumericField>(window, "ChangeSeconds").IsEnabled);
        Assert.All(panel.Children.OfType<RadioButton>(), b => Assert.False(b.IsChecked));
        window.Close();
    }

    /// <summary>
    /// «Elegante» changes in 0,45 s: with the fields at one decimal, loading it rounded it to 0,4
    /// and the next change of another field wrote that down (batch 28k, in WPF too).
    /// </summary>
    [AvaloniaFact]
    public void A_ready_made_set_keeps_its_hundredths_when_another_field_changes()
    {
        using var sample = new StylesSample();
        var (window, viewModel) = sample.Make();
        Open(window);
        var panel = Named<UniformGrid>(window, "TransitionPresetPanel");
        var elegant = panel.Children.OfType<RadioButton>().First(b => (string)b.Content! == "Elegante");
        elegant.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(0.45, Named<Controls.NumericField>(window, "ChangeSeconds").Value);

        // Another field changes: the one with hundredths is read again.
        Named<Controls.NumericField>(window, "ExitSeconds").Value = 1;

        Assert.Equal(0.45, viewModel.CurrentMoves.Change.Seconds);
        Assert.Equal(1, viewModel.CurrentMoves.Exit.Seconds);
        window.Close();
    }

    /// <summary>Every time of the ready-made sets fits the two decimals the fields show, in WPF and here.</summary>
    [Fact]
    public void The_seconds_fields_show_the_hundredths_the_ready_made_sets_use()
    {
        foreach (var preset in BroadcastTransitionPresets.All)
            foreach (var move in new[] { preset.Moves.Enter, preset.Moves.Change, preset.Moves.Exit })
                Assert.Equal(Math.Round(move.Seconds, 2), move.Seconds);

        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "EcclesiaCast.slnx")))
            root = root.Parent;
        var wpf = File.ReadAllText(Path.Combine(root!.FullName, "src", "EcclesiaCast.App", "Views", "BroadcastStyleWindow.xaml"));
        var mac = File.ReadAllText(Path.Combine(root.FullName, "src", "EcclesiaCast.Desktop", "Views", "BroadcastStyleWindow.axaml"));
        foreach (var name in new[] { "EnterSeconds", "ChangeSeconds", "ExitSeconds" })
        {
            Assert.Matches($"NumericField (x:)?Name=\"{name}\"[^>]*Decimals=\"2\"", wpf);
            Assert.Matches($"NumericField (x:)?Name=\"{name}\"[^>]*Decimals=\"2\"", mac);
        }
    }

    [AvaloniaFact]
    public void Transitions_are_saved_with_the_styles_and_the_factory_button_follows_the_open_part()
    {
        using var sample = new StylesSample();
        var (window, viewModel) = sample.Make();
        Open(window);
        Named<RadioButton>(window, "TabAnnouncements").IsChecked = true;
        Named<RadioButton>(window, "PartTransitions").IsChecked = true;
        Named<Controls.NumericField>(window, "MediaSeconds").Value = 1.5;
        Named<Controls.NumericField>(window, "OverlaySeconds").Value = 2;
        Assert.Equal((1.5, 2), (viewModel.Transitions.MediaSeconds, viewModel.Transitions.OverlaySeconds));

        // With the transitions open, the factory button resets them (and the fades, on Anuncios), not the format.
        Named<Slider>(window, "SizeSlider").Value = 70;
        Named<Button>(window, "DefaultsButton").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.Equal((0, 0), (viewModel.Transitions.MediaSeconds, viewModel.Transitions.OverlaySeconds));
        Assert.Equal(70, viewModel.Current.FontSize);

        Named<Controls.NumericField>(window, "MediaSeconds").Value = 1.5;
        Named<Button>(window, "SaveButton").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));

        Assert.Equal(1.5, BroadcastTransitions.Parse(sample.Settings.Get(BroadcastTransitions.SettingKey)).MediaSeconds);
        Assert.Equal(1.5, BroadcastTransitionSettings.Current.MediaSeconds);
        Assert.Equal(70, BroadcastStyles.Load(sample.Settings).Announcements.FontSize);
    }

    [AvaloniaFact]
    public void Cancelling_leaves_the_transitions_as_they_were()
    {
        using var sample = new StylesSample();
        var (window, _) = sample.Make();
        var closed = Open(window);
        Named<RadioButton>(window, "PartTransitions").IsChecked = true;
        Named<Controls.NumericField>(window, "ChangeSeconds").Value = 3;

        Hit(window, PhysicalKey.Escape);

        Assert.True(closed());
        Assert.Null(sample.Settings.Get(BroadcastTransitions.SettingKey));
        Assert.Equal(BroadcastTransitions.Default, BroadcastTransitionSettings.Current);
    }

    /// <summary>Enter searches from the box and from every other control, as WPF's «Buscar» (IsDefault).</summary>
    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("QueryBox")]
    [InlineData("VideosRadio")]
    [InlineData("TabCombo")]
    [InlineData("SearchButton")]
    public void Pixabay_enter_searches(string? focused)
    {
        var (window, library, _) = PixabaySample.Make(withCards: false);
        var closed = Open(window);
        Named<TextBox>(window, "QueryBox").Text = "cielo";
        if (focused is not null)
            FocusOn(Named<Control>(window, focused));

        Hit(window, PhysicalKey.Enter);

        Assert.False(closed());
        Assert.Equal([("cielo", false, 1)], library.Searched);
        Assert.Equal(4, window.ViewModel.Cards.Count);
        Assert.All(window.ViewModel.Cards, card => Assert.NotNull(card.Thumbnail));
        Assert.True(Named<Button>(window, "MoreButton").IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void Enter_on_a_card_searches_and_photos_search_photos()
    {
        var (window, library, _) = PixabaySample.Make();
        Open(window);
        FocusOn(Named<RadioButton>(window, "PhotosRadio"));
        Named<RadioButton>(window, "PhotosRadio").IsChecked = true;
        FocusOn(window.GetVisualDescendants().OfType<ToggleButton>().First(b => b is not RadioButton));

        Hit(window, PhysicalKey.Enter);

        Assert.Equal([("cruz", true, 1)], library.Searched);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("QueryBox")]
    [InlineData("TabCombo")]
    [InlineData("AddButton")]
    public void Pixabay_escape_closes_although_it_is_not_modal(string? focused)
    {
        var (window, library, _) = PixabaySample.Make();
        var closed = Open(window);
        if (focused is not null)
            FocusOn(Named<Control>(window, focused));

        Hit(window, PhysicalKey.Escape);

        Assert.True(closed());
        Assert.Empty(library.Searched);
        Assert.Empty(library.Added);
    }

    [AvaloniaTheory]
    [InlineData("PhotosRadio")]
    [InlineData("card")]
    public void Pixabay_escape_on_photos_or_on_a_card_closes(string focused)
    {
        var (window, library, _) = PixabaySample.Make();
        var closed = Open(window);
        FocusOn(focused == "card"
            ? window.GetVisualDescendants().OfType<ToggleButton>().First(b => b is not RadioButton)
            : Named<Control>(window, focused));

        Hit(window, PhysicalKey.Escape);

        Assert.True(closed());
        Assert.Empty(library.Searched);
        Assert.Empty(library.Added);
    }

    [AvaloniaFact]
    public void Pixabay_downloads_the_chosen_ones_into_the_open_tab()
    {
        var (window, library, _) = PixabaySample.Make();
        Open(window);
        Assert.Equal("Bajar 1", Named<Button>(window, "AddButton").Content);
        Named<ComboBox>(window, "TabCombo").SelectedItem = "Anuncios";
        FocusOn(Named<Button>(window, "AddButton"));

        Hit(window, PhysicalKey.Enter);

        var (hits, query, tab) = Assert.Single(library.Added);
        Assert.Equal([BroadcastSamples.ChosenId], hits.Select(h => h.Id));
        Assert.Equal("Anuncios", tab);
        Assert.Equal("Listo: 1 en la pestaña «Anuncios».", Named<TextBlock>(window, "StatusLine").Text);
        window.Close();
    }

    [AvaloniaFact]
    public void The_pixabay_credit_opens_its_site()
    {
        var (window, _, shell) = PixabaySample.Make();
        Open(window);
        FocusOn(Named<Control>(window, "CreditLink"));

        Hit(window, PhysicalKey.Enter);

        Assert.Equal(["https://pixabay.com"], shell.Opened);
        window.Close();
    }

    [AvaloniaFact]
    public void A_colour_goes_to_its_swatch()
    {
        using var sample = new StylesSample();
        sample.Colors.Answer = "#ABCDEF";
        var (window, viewModel) = sample.Make();
        Open(window);
        FocusOn(Named<Button>(window, "AccentButton"));

        Hit(window, PhysicalKey.Enter);

        Assert.Equal("#ABCDEF", viewModel.Current.AccentColor);
        window.Close();
    }
}
