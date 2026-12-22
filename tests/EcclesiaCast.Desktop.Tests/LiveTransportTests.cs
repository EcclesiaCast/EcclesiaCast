using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.VisualTree;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The controls of the video under LIVE (batch 28k). With a video playing and the box
/// shortened to its least (150), the picture of LIVE was about 20 px tall on the Mac
/// against about 60 on Windows, because the controls took three rows and WPF's two.
/// </summary>
public sealed class LiveTransportTests
{
    /// <summary>The height WPF leaves the picture of LIVE at the same box (the sample «principal-salida-separados-altos»).</summary>
    private const double WpfPictureHeight = 58;

    private static MainWindowTests.OpenWindow Open(bool split = true, bool folded = false)
    {
        var open = new MainWindowTests.OpenWindow(split, video: true, saved: s =>
        {
            s.WriteSize(MainWindowSettings.LiveBoxHeightKey, 150);
            s.WriteSize(MainWindowSettings.PreviewBoxHeightKey, 190);
            s.WriteSize(MainWindowSettings.MergedBoxHeightKey, 150);
        });
        open.Vm.IsTransportFolded = folded;
        open.Window.Height = 800;
        // Without the text tools under them, as the bench draws them: the boxes keep their heights.
        var panel = open.Named<Grid>("RightPanel");
        panel.Children.Remove(open.Named<Control>("ToolsPanel"));
        panel.RowDefinitions[4].MinHeight = 0;
        panel.RowDefinitions[4].Height = GridLength.Auto;
        panel.VerticalAlignment = VerticalAlignment.Top;
        ScreenBenchTests.Settle();
        return open;
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_picture_of_live_with_a_video_is_as_tall_as_in_windows(bool split)
    {
        using var open = Open(split);

        var picture = open.Named<Border>("LiveFrame");
        Assert.True(picture.Bounds.Height >= WpfPictureHeight, $"La imagen del LIVE mide {picture.Bounds.Height}.");
    }

    [AvaloniaFact]
    public void The_controls_of_the_video_take_two_rows_as_in_windows()
    {
        using var open = Open();

        var live = open.Named<Border>("LivePanel");
        var buttons = live.GetVisualDescendants().OfType<StackPanel>().Single(p => p.Name == "TransportButtons");
        var progress = live.GetVisualDescendants().OfType<Slider>().Single(s => s.Name == "TransportProgress");
        var volume = live.GetVisualDescendants().OfType<Slider>().Single(s => s.Maximum == 100);
        var time = live.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "0:42 / 3:10");

        // The buttons and the volume share the first row; the bar and the time, the second.
        Assert.Equal(0, Grid.GetRow(buttons));
        Assert.Equal(1, Grid.GetRow(progress));
        Assert.Equal(1, Grid.GetRow(time));
        Assert.InRange(Math.Abs(Mid(buttons, live) - Mid(volume, live)), 0, 6);
        Assert.True(Mid(progress, live) > Mid(buttons, live));
        Assert.InRange(Math.Abs(Mid(progress, live) - Mid(time, live)), 0, 6);
    }

    [AvaloniaFact]
    public void Folded_the_buttons_go_down_to_the_row_of_the_bar_and_the_volume_goes()
    {
        using var open = Open(folded: true);

        var live = open.Named<Border>("LivePanel");
        var buttons = live.GetVisualDescendants().OfType<StackPanel>().Single(p => p.Name == "TransportButtons");
        var progress = live.GetVisualDescendants().OfType<Slider>().Single(s => s.Name == "TransportProgress");

        Assert.Equal(1, Grid.GetRow(buttons));
        Assert.Equal(1, Grid.GetColumn(progress));
        var fold = live.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "TransportFold");
        Assert.Equal("▸", fold.Content);
        Assert.Equal("Mostrar el volumen y «Sin sonido»", ToolTip.GetTip(fold));
        Assert.DoesNotContain(live.GetVisualDescendants().OfType<Slider>(), s => s.Maximum == 100 && s.IsEffectivelyVisible);
        Assert.True(open.Named<Border>("LiveFrame").Bounds.Height >= WpfPictureHeight);
    }

    /// <summary>
    /// The «%» of the volume goes away when it does not fit (review of 28k), as
    /// WPF's VolumeRow_SizeChanged: on a narrow column the bar keeps its room.
    /// </summary>
    [AvaloniaFact]
    public void The_percent_of_the_volume_hides_when_the_row_is_narrow()
    {
        using var open = Open();
        var live = open.Named<Border>("LivePanel");
        var row = live.GetVisualDescendants().OfType<Grid>().Single(g => g.Name == "TransportVolume");
        var percent = row.Children.OfType<TextBlock>().Single();
        Assert.True(percent.IsVisible);

        row.Width = 120;
        ScreenBenchTests.Settle();
        Assert.False(percent.IsVisible);
        Assert.True(row.Children.OfType<Slider>().Single().Bounds.Width >= 50);

        row.Width = double.NaN;
        ScreenBenchTests.Settle();
        Assert.True(percent.IsVisible);
    }

    /// <summary>WPF's numbers: the percent shows only with 80 left for the bar.</summary>
    [Theory]
    [InlineData(30, 155, false)]
    [InlineData(30, 156, true)]
    public void The_percent_fits_with_the_sum_of_wpf(double button, double row, bool fits) =>
        Assert.Equal(fits, Controls.VolumeRow.PercentFits(row, button));

    /// <summary>
    /// What WPF's XAML says about the controls of the video: two rows, the margins around them
    /// and the sizes of its buttons. The sizes of the picture follow from these, so a change on
    /// one side only fails here.
    /// </summary>
    [Fact]
    public void The_controls_and_their_margins_are_those_of_wpf()
    {
        var wpf = File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.App", "MainWindow.xaml"));
        var mac = File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.Desktop", "Views", "MainWindow.axaml"));

        Assert.Equal(Count(wpf, "VideoTransportTemplate}\""), Count(mac, "VideoTransportTemplate}\""));
        Assert.Equal(Count(wpf, "Margin=\"12,-6,12,8\""), Count(mac, "Margin=\"12,-6,12,8\""));
        Assert.DoesNotContain("Margin=\"12,-4,12,12\"", mac, StringComparison.Ordinal);

        // The template: the same two rows, four columns and button sizes.
        var wpfTemplate = wpf[wpf.IndexOf("x:Key=\"VideoTransportTemplate\"", StringComparison.Ordinal)..];
        wpfTemplate = wpfTemplate[..wpfTemplate.IndexOf("</DataTemplate>", StringComparison.Ordinal)];
        var macTemplate = mac[mac.IndexOf("x:Key=\"VideoTransportTemplate\"", StringComparison.Ordinal)..];
        macTemplate = macTemplate[..macTemplate.IndexOf("</DataTemplate>", StringComparison.Ordinal)];
        Assert.Equal(2, Count(wpfTemplate, "<RowDefinition Height=\"Auto\"/>"));
        Assert.Contains("RowDefinitions=\"Auto,Auto\" ColumnDefinitions=\"Auto,*,Auto,Auto\"", macTemplate, StringComparison.Ordinal);
        Assert.Equal(1, Count(wpfTemplate, "Padding=\"8,1\""));
        Assert.Equal(1, Count(macTemplate, "Padding=\"8,1\""));
        // The three side buttons and the two of the volume are 6 × 1 in both.
        Assert.Equal(5, Count(wpfTemplate, "Padding=\"6,1\""));
        Assert.Equal(5, Count(macTemplate, "Padding=\"6,1\""));
        Assert.Contains("Margin=\"8,0,0,4\"", wpfTemplate, StringComparison.Ordinal);
        Assert.Contains("Margin=\"8,0,0,4\"", macTemplate, StringComparison.Ordinal);
    }

    private static int Count(string text, string part)
    {
        var count = 0;
        for (var at = text.IndexOf(part, StringComparison.Ordinal); at >= 0; at = text.IndexOf(part, at + part.Length, StringComparison.Ordinal))
            count++;
        return count;
    }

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

    private static double Mid(Control control, Visual root) =>
        control.TranslatePoint(new Point(0, control.Bounds.Height / 2), root)!.Value.Y;
}
