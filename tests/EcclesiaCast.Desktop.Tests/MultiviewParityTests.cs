using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The Multivista of WPF keeps its own code for the place it was left at
/// (batch 28h, rule 11); the Mac's is <see cref="MultiviewPlace"/>. Both write
/// the same setting, so a library can go from one system to the other: what
/// WPF does is read from its source here, and a change on one side only fails.
/// </summary>
public sealed partial class MultiviewParityTests
{
    [GeneratedRegex(@"BoundsKey = ""(?<key>[^""]+)""")]
    private static partial Regex KeyLine();

    [GeneratedRegex(@"new Rect\(numbers\[0\], numbers\[1\], Math\.Min\(numbers\[2\], (?<width>\d+)\), (?<height>\d+)\)")]
    private static partial Regex Strip();

    [Fact]
    public void The_place_is_kept_under_the_name_and_in_the_text_of_wpf()
    {
        var wpf = WpfCode();

        Assert.Equal(MultiviewPlace.Key, KeyLine().Match(wpf).Groups["key"].Value);
        // Whole numbers, «;» between them and «;max» at the end.
        Assert.Contains(@"v.ToString(""0"", CultureInfo.InvariantCulture)", wpf, StringComparison.Ordinal);
        Assert.Contains(@"string.Join("";"", numbers)", wpf, StringComparison.Ordinal);
        Assert.Contains(@"WindowState == WindowState.Maximized ? "";max"" : string.Empty", wpf, StringComparison.Ordinal);
        Assert.Contains(@"parts.Length > 4 && parts[4] == ""max""", wpf, StringComparison.Ordinal);
        // What cannot be used: not four numbers, or under the smallest size.
        Assert.Contains("numbers.Any(double.IsNaN) || numbers[2] < MinWidth || numbers[3] < MinHeight", wpf,
            StringComparison.Ordinal);
    }

    /// <summary>The piece of the title bar that has to fall on the desktop is the one WPF asks for.</summary>
    [Fact]
    public void A_place_is_on_the_desktop_when_wpf_says_so()
    {
        var strip = Strip().Match(WpfCode());
        Assert.True(strip.Success, "MultiviewWindow.xaml.cs de WPF ya no prueba el lugar como antes.");
        var width = double.Parse(strip.Groups["width"].Value, CultureInfo.InvariantCulture);
        var height = double.Parse(strip.Groups["height"].Value, CultureInfo.InvariantCulture);

        // A desktop of 1920 × 1080 at 0,0: the strip only touches it past each edge by one.
        Assert.True(new MultiviewPlace(1 - width, 1 - height, 900, 500, false).FallsOn(0, 0, 1920, 1080));
        Assert.False(new MultiviewPlace(-width, 0, 900, 500, false).FallsOn(0, 0, 1920, 1080));
        Assert.False(new MultiviewPlace(0, -height, 900, 500, false).FallsOn(0, 0, 1920, 1080));
        Assert.True(new MultiviewPlace(1919, 1079, 900, 500, false).FallsOn(0, 0, 1920, 1080));
        Assert.False(new MultiviewPlace(1920, 0, 900, 500, false).FallsOn(0, 0, 1920, 1080));
        Assert.False(new MultiviewPlace(0, 1080, 900, 500, false).FallsOn(0, 0, 1920, 1080));
    }

    /// <summary>The same first size, the same smallest size and the same columns and rows.</summary>
    [Fact]
    public void The_window_has_the_sizes_and_the_grid_of_wpf()
    {
        var wpf = XDocument.Load(Path.Combine(Root, "src", "EcclesiaCast.App", "Views", "MultiviewWindow.xaml")).Root!;
        var ours = XDocument.Load(Path.Combine(Root, "src", "EcclesiaCast.Desktop", "Views", "MultiviewWindow.axaml")).Root!;

        foreach (var size in new[] { "Width", "Height", "MinWidth", "MinHeight" })
            Assert.Equal(wpf.Attribute(size)!.Value, ours.Attribute(size)!.Value);

        var wpfGrid = wpf.Elements().Single(e => e.Name.LocalName == "Grid");
        var ourGrid = ours.Elements().Single(e => e.Name.LocalName == "Grid");
        Assert.Equal(Lengths(wpfGrid, "ColumnDefinition", "Width"), ourGrid.Attribute("ColumnDefinitions")!.Value);
        Assert.Equal(Lengths(wpfGrid, "RowDefinition", "Height"), ourGrid.Attribute("RowDefinitions")!.Value);
        Assert.Equal(wpfGrid.Attribute("Margin")!.Value, ourGrid.Attribute("Margin")!.Value);
    }

    private static string Lengths(XElement grid, string definition, string length) =>
        string.Join(",", grid.Descendants().Where(e => e.Name.LocalName == definition).Select(e => e.Attribute(length)!.Value));

    private static string WpfCode() =>
        File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.App", "Views", "MultiviewWindow.xaml.cs"));

    private static string Root
    {
        get
        {
            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "EcclesiaCast.slnx")))
                folder = folder.Parent;
            return folder!.FullName;
        }
    }
}
