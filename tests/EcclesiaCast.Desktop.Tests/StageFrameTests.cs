using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Media;
using EcclesiaCast.Core.Stage;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.ViewModels;
using Path = System.IO.Path;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The frame and the fill of the boxes of the stage screen (batch 28k): WPF draws them (and
/// its designer offers them) since 1.6; the Mac drew neither and had no way to choose them.
/// </summary>
public sealed class StageFrameTests
{
    private static (StageBoxView View, SlideDrawing Drawing) Draw(StageBox box)
    {
        var view = new StageBoxView(box, null);
        var canvas = new Canvas { Width = SlideDrawing.Width, Height = SlideDrawing.Height };
        canvas.Children.Add(view);
        return (view, new SlideDrawing(canvas));
    }

    private static StageBox Box(Action<StageBox>? change = null)
    {
        var box = new StageBox { Kind = StageBoxKind.FixedText, Text = "x", X = 100, Y = 100, Width = 400, Height = 200, FontSize = 40 };
        change?.Invoke(box);
        return box;
    }

    private static (int B, int G, int R) At(SlideDrawing drawing, double x, double y) =>
        MediaBrightnessTests.Pixel(drawing.Capture(), (int)x, (int)y);

    // ── Dibujo ───────────────────────────────────────────────────

    [AvaloniaFact]
    public void A_bare_box_has_no_frame_and_no_fill()
    {
        var (view, drawing) = Draw(Box());
        using (drawing)
        {
            Assert.Null(view.Background);
            Assert.Null(view.BorderBrush);
            Assert.Equal(new Thickness(0), view.BorderThickness);
        }
    }

    [AvaloniaFact]
    public void A_frame_is_drawn_with_its_width_and_colour()
    {
        var (view, drawing) = Draw(Box(b => { b.BorderWidth = 8; b.BorderColor = "#FF8800"; }));
        using (drawing)
        {
            Assert.Equal(new Thickness(8), view.BorderThickness);
            Assert.Equal(Color.Parse("#FF8800"), Assert.IsType<SolidColorBrush>(view.BorderBrush).Color);

            // The first pixels in from the edge are the frame's.
            var (b, g, r) = At(drawing, 100 + 3, 100 + 100);
            Assert.InRange(r, 0xFF - 2, 0xFF);
            Assert.InRange(g, 0x88 - 2, 0x88 + 2);
            Assert.InRange(b, 0, 2);
            // And the inside is the stage's black.
            var (bi, gi, ri) = At(drawing, 100 + 30, 100 + 30);
            Assert.Equal((0, 0, 0), (bi, gi, ri));
        }
    }

    [AvaloniaFact]
    public void A_solid_fill_is_drawn_with_its_opacity_over_the_black_of_the_stage()
    {
        var (view, drawing) = Draw(Box(b => { b.Fill = StageFill.Solid; b.FillColor = "#2040C0"; b.FillOpacity = 0.5; }));
        using (drawing)
        {
            var (b, g, r) = At(drawing, 100 + 10, 100 + 10);
            Assert.InRange(r, 0x20 / 2 - 2, 0x20 / 2 + 2);
            Assert.InRange(g, 0x40 / 2 - 2, 0x40 / 2 + 2);
            Assert.InRange(b, 0xC0 / 2 - 2, 0xC0 / 2 + 2);
            Assert.Equal(0.5, view.Background!.Opacity);
        }
    }

    [AvaloniaFact]
    public void A_gradient_goes_from_the_top_colour_to_the_bottom_one()
    {
        var (_, drawing) = Draw(Box(b => { b.Fill = StageFill.Gradient; b.FillColor = "#FF0000"; b.FillColor2 = "#0000FF"; }));
        using (drawing)
        {
            var (bt, _, rt) = At(drawing, 100 + 5, 100 + 2);
            Assert.True(rt > 230 && bt < 25, $"Arriba: R {rt} B {bt}");
            var (bb, _, rb) = At(drawing, 100 + 5, 100 + 197);
            Assert.True(bb > 230 && rb < 25, $"Abajo: R {rb} B {bb}");
        }
    }

    [AvaloniaFact]
    public void The_fill_of_the_same_colour_as_the_frame_takes_it_and_nothing_without_a_frame()
    {
        var (withFrame, drawing) = Draw(Box(b => { b.BorderWidth = 4; b.BorderColor = "#336699"; b.Fill = StageFill.Border; }));
        using (drawing)
            Assert.Equal(Color.Parse("#336699"), Assert.IsType<SolidColorBrush>(withFrame.Background).Color);

        var (without, drawing2) = Draw(Box(b => b.Fill = StageFill.Border));
        using (drawing2)
            Assert.Null(without.Background);
    }

    [AvaloniaFact]
    public void The_mirror_has_a_frame_but_no_fill()
    {
        var (view, drawing) = Draw(Box(b =>
        {
            b.Kind = StageBoxKind.Mirror;
            b.BorderWidth = 6;
            b.Fill = StageFill.Solid;
        }));
        using (drawing)
        {
            Assert.Equal(new Thickness(6), view.BorderThickness);
            Assert.Null(view.Background);
        }
    }

    [AvaloniaFact]
    public void The_footer_notice_keeps_the_fill_and_frame_the_operator_chose()
    {
        var (bare, drawing) = Draw(Box(b => b.Kind = StageBoxKind.Overlay));
        using (drawing)
        {
            // Without a choice, the band shows only with a notice (the editor has the sample).
            Assert.NotNull(bare.Background);
            Assert.Equal(new Thickness(0, 3, 0, 0), bare.BorderThickness);
        }

        var (chosen, drawing2) = Draw(Box(b =>
        {
            b.Kind = StageBoxKind.Overlay;
            b.Fill = StageFill.Solid;
            b.FillColor = "#112233";
            b.BorderWidth = 5;
        }));
        using (drawing2)
        {
            Assert.Equal(Color.Parse("#112233"), Assert.IsType<SolidColorBrush>(chosen.Background).Color);
            Assert.Equal(new Thickness(5), chosen.BorderThickness);
        }
    }

    // ── Lo que dice el código de WPF ─────────────────────────────

    [Fact]
    public void The_frame_and_the_fill_are_drawn_as_wpf_draws_them()
    {
        var wpf = File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.App", "Controls", "StageBoxView.cs"));
        var mac = File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.Desktop", "Controls", "StageBoxView.cs"));

        foreach (var code in new[] { wpf, mac })
        {
            Assert.Contains("colors.Count == 0 || Box.FillOpacity <= 0 || Box.Kind == StageBoxKind.Mirror", code, StringComparison.Ordinal);
            Assert.Contains("Math.Clamp(Box.FillOpacity, 0, 1)", code, StringComparison.Ordinal);
            Assert.Contains("BorderThickness = new Thickness(Box.BorderWidth)", code, StringComparison.Ordinal);
            Assert.Contains("ParseBrush(Box.BorderColor)", code, StringComparison.Ordinal);
            Assert.Contains("Box.FillColors.Count > 0", code, StringComparison.Ordinal);
            Assert.Contains("new Thickness(0, 3, 0, 0)", code, StringComparison.Ordinal);
            Assert.Contains("0x2F, 0x63, 0xC9", code, StringComparison.Ordinal);
            Assert.Contains("0x1B, 0x24, 0x36", code, StringComparison.Ordinal);
        }

        // «Top to bottom»: WPF says 90 degrees; here the two ends of the vertical.
        Assert.Contains("new LinearGradientBrush(ColorOf(colors[0]), ColorOf(colors[1]), 90)", wpf, StringComparison.Ordinal);
        Assert.Contains("new RelativePoint(0.5, 0, RelativeUnit.Relative)", mac, StringComparison.Ordinal);
        Assert.Contains("new RelativePoint(0.5, 1, RelativeUnit.Relative)", mac, StringComparison.Ordinal);
    }

    [Fact]
    public void The_designer_offers_the_same_options_as_wpfs()
    {
        var wpf = File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.App", "Views", "StageDesignerWindow.xaml.cs"));

        // The four fills, in WPF's order, with its words.
        var choices = StageDesignerViewModel.FillChoices;
        Assert.Equal([StageFill.None, StageFill.Solid, StageFill.Gradient, StageFill.Border], choices.Select(c => c.Fill));
        foreach (var choice in choices)
            Assert.Contains($"\"{choice.Text}\"", wpf, StringComparison.Ordinal);

        foreach (var text in new[]
        {
            "Este recuadro no tiene borde, así que no hay color que tomar: se ve sin relleno. Ponele borde arriba.",
            "⚠ La letra casi no se lee sobre este relleno (contraste ",
        })
            Assert.Contains(text, wpf, StringComparison.Ordinal);

        // The limits of the fields.
        Assert.Contains("Math.Clamp(_lastBorderWidth, 1, StageBox.MaxBorderWidth)", wpf, StringComparison.Ordinal);
        Assert.Contains("Math.Clamp(FillOpacityField.Value / 100, 0.05, 1)", wpf, StringComparison.Ordinal);
    }

    // ── El editor ────────────────────────────────────────────────

    private static (StageDesignerWindow Window, StageDesignerViewModel Vm) Editor()
    {
        var (window, vm) = StageDesignerSample.Make(new FakeColorPicker { Answer = "#112233" });
        window.Show();
        ScreenBenchTests.Settle();
        return (window, vm);
    }

    private static T Named<T>(Window window, string name) where T : Control => window.FindControl<T>(name)!;

    private static void Click(Control control) => control.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    [AvaloniaFact]
    public void A_border_is_put_on_and_taken_off_with_the_last_width()
    {
        var (window, vm) = Editor();
        var box = vm.Selected!;
        Assert.False(Named<CheckBox>(window, "BorderBox").IsChecked);
        Assert.False(Named<StackPanel>(window, "BorderOptions").IsEnabled);

        var check = Named<CheckBox>(window, "BorderBox");
        check.IsChecked = true;
        Click(check);
        Assert.Equal(StageBox.DefaultBorderWidth, box.BorderWidth);
        Assert.True(Named<StackPanel>(window, "BorderOptions").IsEnabled);

        Named<NumericField>(window, "BorderWidthField").Value = 12;
        Assert.Equal(12, box.BorderWidth);

        check.IsChecked = false;
        Click(check);
        Assert.Equal(0, box.BorderWidth);

        // Put on again, it comes back as thick as it was.
        check.IsChecked = true;
        Click(check);
        Assert.Equal(12, box.BorderWidth);
        window.Close();
    }

    [AvaloniaFact]
    public void The_colour_of_the_border_is_asked_and_kept()
    {
        var (window, vm) = Editor();
        var box = vm.Selected!;
        box.BorderWidth = 4;

        Click(Named<Button>(window, "BorderColorButton"));

        Assert.Equal("#112233", box.BorderColor);
        window.Close();
    }

    [AvaloniaFact]
    public void The_border_of_this_box_goes_to_all_of_them()
    {
        var (window, vm) = Editor();
        var box = vm.Selected!;
        box.BorderWidth = 7;
        box.BorderColor = "#445566";

        Click(Named<Button>(window, "BorderAllButton"));

        Assert.All(vm.Current.Boxes, b =>
        {
            Assert.Equal(7, b.BorderWidth);
            Assert.Equal("#445566", b.BorderColor);
        });
        window.Close();
    }

    [AvaloniaFact]
    public void The_fill_options_follow_the_kind_of_fill()
    {
        var (window, vm) = Editor();
        var fills = Named<ComboBox>(window, "FillBox");
        var options = Named<StackPanel>(window, "FillOptions");
        var bottom = Named<Button>(window, "FillColor2Button");
        Assert.False(options.IsVisible);

        fills.SelectedIndex = 1;
        Assert.Equal(StageFill.Solid, vm.Selected!.Fill);
        Assert.True(options.IsVisible);
        Assert.False(bottom.IsVisible);
        Assert.Equal("Color", Named<TextBlock>(window, "FillColorLabel").Text);

        fills.SelectedIndex = 2;
        Assert.Equal(StageFill.Gradient, vm.Selected.Fill);
        Assert.True(bottom.IsVisible);
        Assert.Equal("Arriba", Named<TextBlock>(window, "FillColorLabel").Text);

        fills.SelectedIndex = 3;
        Assert.Equal(StageFill.Border, vm.Selected.Fill);
        Assert.False(options.IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void The_colours_and_the_opacity_of_the_fill_are_kept()
    {
        var (window, vm) = Editor();
        var box = vm.Selected!;
        Named<ComboBox>(window, "FillBox").SelectedIndex = 2;

        Click(Named<Button>(window, "FillColorButton"));
        Assert.Equal("#112233", box.FillColor);
        Click(Named<Button>(window, "FillColor2Button"));
        Assert.Equal("#112233", box.FillColor2);

        Named<NumericField>(window, "FillOpacityField").Value = 60;
        Assert.Equal(0.6, box.FillOpacity, 3);
        Named<NumericField>(window, "FillOpacityField").Value = 5;
        Assert.Equal(0.05, box.FillOpacity, 3);
        window.Close();
    }

    [AvaloniaFact]
    public void A_fill_that_hides_the_letters_warns_and_the_button_fixes_the_colour()
    {
        var (window, vm) = Editor();
        var box = vm.Selected!;
        var note = Named<TextBlock>(window, "ContrastNote");
        var fix = Named<Button>(window, "FixContrastButton");
        Assert.False(note.IsVisible);
        Assert.False(fix.IsVisible);

        // White letters over a white fill.
        box.Color = "#FFFFFF";
        box.FillColor = "#FFFFFF";
        Named<ComboBox>(window, "FillBox").SelectedIndex = 1;

        Assert.True(note.IsVisible);
        Assert.StartsWith("⚠ La letra casi no se lee sobre este relleno (contraste ", note.Text);
        Assert.True(fix.IsVisible);

        Click(fix);

        Assert.Equal("#000000", box.Color.ToUpperInvariant());
        Assert.False(note.IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void A_fill_like_the_border_without_one_says_so()
    {
        var (window, vm) = Editor();
        Named<ComboBox>(window, "FillBox").SelectedIndex = 3;

        var note = Named<TextBlock>(window, "ContrastNote");
        Assert.True(note.IsVisible);
        Assert.StartsWith("Este recuadro no tiene borde", note.Text);
        Assert.False(Named<Button>(window, "FixContrastButton").IsVisible);
        Assert.Equal(StageFill.Border, vm.Selected!.Fill);
        window.Close();
    }

    [AvaloniaFact]
    public void The_box_on_the_surface_follows_the_frame_and_the_fill_the_designer_sets()
    {
        var (window, vm) = Editor();
        var box = vm.Selected!;
        var check = Named<CheckBox>(window, "BorderBox");
        check.IsChecked = true;
        Click(check);
        Named<ComboBox>(window, "FillBox").SelectedIndex = 1;

        var view = Named<Canvas>(window, "Surface").Children.OfType<StageBoxView>().Single(v => ReferenceEquals(v.Box, box));
        Assert.Equal(new Thickness(StageBox.DefaultBorderWidth), view.BorderThickness);
        Assert.NotNull(view.Background);
        window.Close();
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
}
