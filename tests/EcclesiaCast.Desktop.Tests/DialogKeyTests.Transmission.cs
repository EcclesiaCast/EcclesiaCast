using Avalonia.Controls;
using Avalonia.Headless.XUnit;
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

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("FollowCheck")]
    [InlineData("PlGlass")]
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
