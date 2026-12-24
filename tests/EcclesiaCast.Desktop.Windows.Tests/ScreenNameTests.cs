using EcclesiaCast.Platform.Windows;

namespace EcclesiaCast.Desktop.Windows.Tests;

/// <summary>The screens go by the name the WPF program keeps.</summary>
public sealed class ScreenNameTests
{
    [Fact]
    public void A_screen_of_this_computer_has_the_systems_name_and_a_made_up_one_has_none()
    {
        var found = 0;
        // The test process may not know the pixels of a scaled screen: the
        // size it is told for the main one is asked back.
        var width = GetSystemMetrics(0);
        var height = GetSystemMetrics(1);
        if (WindowsScreenNames.At(0, 0, width, height) is { } name)
        {
            Assert.StartsWith(@"\\.\DISPLAY", name);
            found++;
        }

        Assert.Equal(1, found);
        Assert.Null(WindowsScreenNames.At(-999999, 0, 1, 1));
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);
}
