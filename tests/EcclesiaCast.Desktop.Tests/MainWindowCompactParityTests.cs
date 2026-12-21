using System.Globalization;
using System.Text.RegularExpressions;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The thin top bar and the heights of LIVE and PREVIEW (batch 28i): the
/// decisions are <see cref="MainLayout"/>'s and are shared, but the numbers
/// that dress them are written in both windows (rule 11). WPF's are read from
/// its source here, so a change on one side only fails.
/// </summary>
public sealed partial class MainWindowCompactParityTests
{
    [GeneratedRegex(@"new ScaleTransform\((?<x>[\d.]+), (?<y>[\d.]+)\)")]
    private static partial Regex Scale();

    [GeneratedRegex(@"ScreenButtons\.Margin = new Thickness\(plan\.TopBarCompact \? (?<thin>\d+) : (?<wide>\d+), 0, 0, 0\)")]
    private static partial Regex ButtonsMargin();

    [GeneratedRegex(@"TopBar\.Padding = new Thickness\(14, plan\.TopBarCompact \? (?<thin>\d+) : (?<wide>\d+), 14, plan\.TopBarCompact \? \k<thin> : \k<wide>\)")]
    private static partial Regex BarPadding();

    [Fact]
    public void The_thin_bar_is_as_small_as_the_one_of_wpf()
    {
        var wpf = WpfLayout();

        var scale = Scale().Match(wpf);
        Assert.True(scale.Success, "MainWindow.Layout.cs de WPF ya no achica la barra con una escala.");
        Assert.Equal(MainWindow.TopBarShrink, double.Parse(scale.Groups["x"].Value, CultureInfo.InvariantCulture));
        Assert.Equal(scale.Groups["x"].Value, scale.Groups["y"].Value);

        var margin = ButtonsMargin().Match(wpf);
        Assert.True(margin.Success, "WPF ya no pone el margen de los botones como antes.");
        Assert.Equal(("4", "24"), (margin.Groups["thin"].Value, margin.Groups["wide"].Value));

        var padding = BarPadding().Match(wpf);
        Assert.True(padding.Success, "WPF ya no pone el relleno de la barra como antes.");
        Assert.Equal(("2", "9"), (padding.Groups["thin"].Value, padding.Groups["wide"].Value));

        // The title goes and the little button turns over.
        Assert.Contains("TopBarTitle.Visibility = Shown(!plan.TopBarCompact)", wpf, StringComparison.Ordinal);
        Assert.Contains(@"TopBarCompactButton.Content = plan.TopBarCompact ? ""▾"" : ""▴""", wpf, StringComparison.Ordinal);
    }

    /// <summary>What the dividers keep, and the rows they move, are the same.</summary>
    [Fact]
    public void The_heights_of_the_boxes_are_kept_and_placed_as_in_wpf()
    {
        var wpf = WpfLayout();

        Assert.Contains("row.Height = height is > 0 and var h ? new GridLength(h) : GridLength.Auto;", wpf, StringComparison.Ordinal);
        Assert.Contains("row.MinHeight = height is > 0 ? MainLayout.OutputBoxMinHeight : 0;", wpf, StringComparison.Ordinal);
        Assert.Contains("row.Height.IsAbsolute && row.ActualHeight > 0 ? row.ActualHeight : null", wpf, StringComparison.Ordinal);
        Assert.Contains("rightRows[1].Height = new GridLength(10);", wpf, StringComparison.Ordinal);
        Assert.Contains("rightRows[3].Height = new GridLength(10);", wpf, StringComparison.Ordinal);
        Assert.Contains("OutputToolsSplitter.Visibility = Shown(plan.ToolsOpen);", wpf, StringComparison.Ordinal);
        Assert.Contains("OutputBoxesSplitter.Visibility = Shown(_layout.OutputSplit);", wpf, StringComparison.Ordinal);
    }

    /// <summary>A library goes from Windows to the Mac and back: the names are the same ones.</summary>
    [Fact]
    public void The_settings_have_the_names_windows_reads()
    {
        Assert.Equal("layout.topbar.compact", MainWindowSettings.TopBarCompactKey);
        Assert.Equal("layout.live.height", MainWindowSettings.LiveBoxHeightKey);
        Assert.Equal("layout.preview.height", MainWindowSettings.PreviewBoxHeightKey);
        Assert.Equal("layout.output.height", MainWindowSettings.MergedBoxHeightKey);
        Assert.Contains(MainWindowSettings.TopBarCompactKey, MainLayout.FoldKeys);
    }

    private static string WpfLayout() =>
        File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.App", "MainWindow.Layout.cs"));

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
