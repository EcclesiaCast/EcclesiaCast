using EcclesiaCast.Core.Ui;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>Which keys a Mac lets the operator give to an action (Ajustes → Atajos).</summary>
public sealed class MacShortcutsTests
{
    [Theory]
    [InlineData(true, false, "B")]
    [InlineData(true, true, "1")]
    [InlineData(true, false, "5")]
    [InlineData(false, false, "F5")]
    [InlineData(false, false, "F12")]
    public void A_free_key_can_be_given(bool command, bool shift, string key) =>
        Assert.Null(MacShortcuts.Check(command, shift, option: false, control: false, key));

    [Theory]
    // The screen buttons, the program's and the system's keys.
    [InlineData(true, false, "1")]
    [InlineData(true, false, "4")]
    [InlineData(true, false, "Q")]
    [InlineData(true, false, "W")]
    [InlineData(true, false, "K")]
    [InlineData(true, false, "G")]
    [InlineData(true, true, "Z")]
    [InlineData(true, true, "4")]
    [InlineData(false, false, "F1")]
    [InlineData(false, false, "F10")]
    // Show the desktop, VoiceOver and the picture of the Touch Bar.
    [InlineData(false, false, "F11")]
    [InlineData(true, false, "F5")]
    [InlineData(true, true, "6")]
    // A letter alone writes; a key the program or the system uses.
    [InlineData(false, false, "B")]
    [InlineData(false, false, "Escape")]
    [InlineData(true, false, "Left")]
    public void A_taken_key_cannot_be_given(bool command, bool shift, string key)
    {
        var why = MacShortcuts.Check(command, shift, option: false, control: false, key);

        Assert.NotNull(why);
        Assert.DoesNotContain("Ctrl", why);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Option_and_control_are_not_taken(bool option, bool control) =>
        Assert.NotNull(MacShortcuts.Check(command: true, shift: false, option, control, "B"));

    [Fact]
    public void A_saved_shortcut_is_written_with_the_signs_of_a_Mac()
    {
        Assert.Equal("⌘⇧3", MacShortcuts.Display(new ShortcutGesture(true, true, "3")));
        Assert.Equal("F7", MacShortcuts.Display(new ShortcutGesture(false, false, "F7")));
    }
}
