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
}
