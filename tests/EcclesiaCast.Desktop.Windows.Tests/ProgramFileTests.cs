using System.Diagnostics;
using System.Runtime.InteropServices;

namespace EcclesiaCast.Desktop.Windows.Tests;

/// <summary>What Windows shows of the program's file: its name, its version and its icon.</summary>
public sealed class ProgramFileTests
{
    private static string Program => Path.Combine(AppContext.BaseDirectory, "EcclesiaCast.Desktop.Windows.exe");

    [Fact]
    public void The_executable_carries_the_name_the_version_and_the_icon()
    {
        var info = FileVersionInfo.GetVersionInfo(Program);

        Assert.Equal("EcclesiaCast", info.ProductName);
        Assert.Equal("EcclesiaCast", info.FileDescription);
        Assert.False(string.IsNullOrWhiteSpace(info.ProductVersion));
        Assert.True(ExtractIconEx(Program, -1, IntPtr.Zero, IntPtr.Zero, 0) > 0);
    }

    /// <summary>With -1 it only counts the icons of the file.</summary>
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "ExtractIconExW")]
    private static extern uint ExtractIconEx(string file, int index, IntPtr large, IntPtr small, uint count);
}
