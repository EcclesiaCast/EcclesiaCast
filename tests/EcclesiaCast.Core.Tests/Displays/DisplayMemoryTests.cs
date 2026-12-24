using EcclesiaCast.Core.Displays;

namespace EcclesiaCast.Core.Tests.Displays;

/// <summary>Finding a screen again: in the middle of a service and from one service to the next.</summary>
public class DisplayMemoryTests
{
    private const string One = @"\\.\DISPLAY1";
    private const string Two = @"\\.\DISPLAY2";
    private const string Three = @"\\.\DISPLAY3";

    private static DisplayInfo Screen(string name, int x, string? monitor, bool primary = false, int twins = 1) =>
        new(name, x, 0, 1920, 1080, primary, Monitor: monitor, Twins: twins);

    [Fact]
    public void Of_two_equal_monitors_the_operators_is_not_taken_when_the_projector_goes()
    {
        var wanted = Screen(Two, 1920, "DELL", twins: 2);

        // Windows left the operator's alone with its number, or gave it the other's.
        Assert.Null(DisplayMemory.Find(wanted, [Screen(One, 0, "DELL", primary: true)]));
        Assert.Null(DisplayMemory.Find(wanted, [Screen(Two, 0, "DELL", primary: true)]));
    }

    [Fact]
    public void Of_two_equal_monitors_the_one_that_did_not_move_is_still_itself()
    {
        var wanted = Screen(Two, 1920, "DELL", twins: 2);
        var left = Screen(Two, 1920, "DELL");

        Assert.Equal(left, DisplayMemory.Find(wanted, [Screen(One, 0, "HP", primary: true), left]));
    }

    [Fact]
    public void On_a_Mac_the_numbered_name_of_the_screen_that_is_left_is_not_followed()
    {
        // «DELL» (operator) and «DELL (2)» (projector): the projector goes.
        var wanted = Screen("DELL (2)", 1920, "DELL", twins: 2);
        Assert.Null(DisplayMemory.Find(wanted, [Screen("DELL", 0, null, primary: true)]));

        // «DELL» was the projector and the operator's «DELL (2)» is now «DELL».
        wanted = Screen("DELL", 1920, "DELL", twins: 2);
        Assert.Null(DisplayMemory.Find(wanted, [Screen("DELL", 0, null, primary: true)]));
    }

    [Fact]
    public void A_moment_without_the_systems_name_does_not_lose_the_screen()
    {
        var wanted = Screen(Two, 1920, "EPSON");
        var unnamed = Screen("EPSON", 1920, null);

        Assert.Equal(unnamed, DisplayMemory.Find(wanted, [Screen(One, 0, "HP", primary: true), unnamed]));
        Assert.Equal(wanted, DisplayMemory.Find(unnamed, [Screen(One, 0, "HP", primary: true), wanted]));
    }

    [Fact]
    public void A_number_that_is_now_another_monitors_is_looked_for_by_the_monitor()
    {
        var note = DisplayMemory.MonitorNote(Screen(Two, 1920, "EPSON"));

        DisplayInfo[] swapped = [Screen(Two, 0, "HP", primary: true), Screen(Three, 1920, "EPSON")];
        Assert.Equal((Three, false), DisplayMemory.Recall(Two, note, swapped));

        // The projector is not there: the number is another monitor's, only a guess.
        Assert.Equal((Two, true), DisplayMemory.Recall(Two, note, [Screen(Two, 0, "HP", primary: true)]));
        Assert.Equal((Two, false), DisplayMemory.Recall(Two, note, [Screen(One, 0, "HP", primary: true), Screen(Two, 1920, "EPSON")]));
    }

    [Fact]
    public void One_of_two_equal_monitors_alone_is_only_a_guess()
    {
        var note = DisplayMemory.MonitorNote(Screen(Two, 1920, "DELL", twins: 2));

        Assert.Equal((Two, true), DisplayMemory.Recall(Two, note, [Screen(One, 0, "DELL", primary: true)]));
        Assert.Equal((Two, true), DisplayMemory.Recall(Two, note, [Screen(Two, 0, "DELL", primary: true)]));
    }

    [Fact]
    public void A_note_of_another_choice_or_none_changes_nothing()
    {
        DisplayInfo[] screens = [Screen(One, 0, "HP", primary: true), Screen(Three, 1920, "EPSON")];
        var note = DisplayMemory.MonitorNote(Screen(Two, 1920, "EPSON"));

        // WPF chose \\.\DISPLAY1 afterwards; and what WPF alone wrote has no note.
        Assert.Equal((One, false), DisplayMemory.Recall(One, note, screens));
        Assert.Equal((One, false), DisplayMemory.Recall(One, null, screens));
        Assert.Equal((Three, false), DisplayMemory.Recall("EPSON", null, screens));
        Assert.Null(DisplayMemory.MonitorNote(Screen(Two, 1920, null)));
    }
}
