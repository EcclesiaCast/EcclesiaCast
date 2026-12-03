using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;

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
}
