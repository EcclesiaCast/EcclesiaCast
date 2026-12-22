using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.VisualTree;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Rendering;
using Path = System.IO.Path;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The cards of the slide grid (batch 28k): the Avalonia <c>SlideThumbnail</c>
/// draws the slide as WPF's does, with the song's background under a veil of
/// its tab's «Brillo», and what it draws around the words (a sermon's card,
/// its bar and the extra boxes). Nothing here moves, so nothing waits for a clock.
/// </summary>
public sealed class ThumbnailTests
{
    private static SlideThumbnail Card(SlideContent? slide, IImage? backdrop = null, double brightness = 0)
    {
        var card = new SlideThumbnail
        {
            Width = 480,
            Height = 270,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Slide = slide,
            Backdrop = backdrop,
            BackdropBrightness = brightness,
        };
        return card;
    }

    private static SlideTheme Theme(string color = "#204060") => new() { BackgroundColor = color, ShowCaption = false };

    private static (int B, int G, int R) At(SlideDrawing drawing, int x, int y) =>
        MediaBrightnessTests.Pixel(drawing.Capture(), x, y);

    private static WriteableBitmap Grey()
    {
        var bitmap = new WriteableBitmap(new PixelSize(160, 90), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        using var pixels = bitmap.Lock();
        unsafe
        {
            for (var y = 0; y < 90; y++)
            {
                var row = (uint*)((byte*)pixels.Address + (long)y * pixels.RowBytes);
                for (var x = 0; x < 160; x++)
                    row[x] = 0xFF808080;
            }
        }

        return bitmap;
    }

    [AvaloniaFact]
    public void The_card_draws_the_words_on_the_theme_colour()
    {
        var card = Card(new SlideContent("Aleluya", Theme: Theme()));
        using var drawing = new SlideDrawing(card);

        var words = card.Layers.GetVisualDescendants().OfType<TextBlock>().Single();
        Assert.Equal("Aleluya", words.Text);
        // The same size the projector picks, at the size of the 1920×1080 canvas.
        var fit = SlideTextFit.Fit(EcclesiaCast.Desktop.Platform.AvaloniaTextMetrics.Current, card.Slide, "Aleluya", null, 1.0);
        Assert.Equal(fit.FontSize, words.FontSize);

        var (b, g, r) = At(drawing, 4, 4);
        Assert.InRange(r, 0x20 - 2, 0x20 + 2);
        Assert.InRange(g, 0x40 - 2, 0x40 + 2);
        Assert.InRange(b, 0x60 - 2, 0x60 + 2);
    }

    [AvaloniaFact]
    public void Without_a_slide_the_card_is_only_the_background()
    {
        var card = Card(null);
        using var drawing = new SlideDrawing(card);

        Assert.Empty(card.Layers.GetVisualDescendants().OfType<TextBlock>());
    }

    [AvaloniaTheory]
    [InlineData(-50)]
    [InlineData(-100)]
    [InlineData(40)]
    [InlineData(100)]
    public void The_veil_of_the_tab_darkens_or_lightens_the_background_of_the_card(int brightness)
    {
        var card = Card(new SlideContent("Aleluya", Theme: Theme()), Grey(), brightness);
        using var drawing = new SlideDrawing(card);

        // A grey (128) under the veil: black at o gives 128·(1−o), white 128 + 127·o.
        var opacity = MediaTabRule.VeilOpacity(brightness);
        var expected = brightness < 0 ? 128 * (1 - opacity) : 128 + 127 * opacity;
        var (b, g, r) = At(drawing, 4, 4);
        Assert.InRange(r, expected - 3, expected + 3);
        Assert.InRange(g, expected - 3, expected + 3);
        Assert.InRange(b, expected - 3, expected + 3);
    }

    [AvaloniaFact]
    public void The_veil_goes_over_the_picture_and_under_the_dimmer_and_the_words()
    {
        var theme = Theme();
        theme.BackgroundDim = 0.3;
        var card = Card(new SlideContent("Aleluya", Theme: theme), Grey(), -40);
        using var drawing = new SlideDrawing(card);

        var layers = card.Layers.Children;
        var picture = layers.OfType<Image>().Single();
        var veil = layers.OfType<Rectangle>().First();
        var dimmer = layers.OfType<Rectangle>().Last();
        Assert.NotSame(veil, dimmer);
        Assert.True(layers.IndexOf(picture) < layers.IndexOf(veil));
        Assert.True(layers.IndexOf(veil) < layers.IndexOf(dimmer));
        Assert.True(layers.IndexOf(dimmer) < layers.IndexOf(layers.OfType<Grid>().First()));
        Assert.Equal(Brushes.Black, veil.Fill);
        Assert.Equal(MediaTabRule.VeilOpacity(-40), veil.Opacity);
    }

    [AvaloniaFact]
    public void Brightness_alone_draws_no_veil_without_a_picture_of_its_own()
    {
        var card = Card(new SlideContent("Aleluya", Theme: Theme()), null, -60);
        using var drawing = new SlideDrawing(card);

        Assert.Empty(card.Layers.Children.OfType<Rectangle>());
    }

    [AvaloniaFact]
    public void Brightness_zero_draws_no_veil()
    {
        var card = Card(new SlideContent("Aleluya", Theme: Theme()), Grey(), 0);
        using var drawing = new SlideDrawing(card);

        Assert.Empty(card.Layers.Children.OfType<Rectangle>());
    }

    [AvaloniaFact]
    public void A_change_of_brightness_draws_the_card_again()
    {
        var card = Card(new SlideContent("Aleluya", Theme: Theme()), Grey(), 0);
        using var drawing = new SlideDrawing(card);

        card.BackdropBrightness = -80;
        drawing.Settle();

        Assert.Single(card.Layers.Children.OfType<Rectangle>());
        var (b, _, _) = At(drawing, 4, 4);
        Assert.InRange(b, 128 * (1 - MediaTabRule.VeilOpacity(-80)) - 3, 128 * (1 - MediaTabRule.VeilOpacity(-80)) + 3);
    }

    /// <summary>
    /// A song's own colour or gradient (tanda R) goes in the theme of its
    /// slides (<c>ShownSongTheme</c>), in place of the theme's picture: the
    /// card draws it, as WPF's does (review of 28k: the batch thought it missing).
    /// </summary>
    [AvaloniaFact]
    public void A_songs_own_gradient_is_drawn_instead_of_the_themes_picture()
    {
        var theme = Theme();
        theme.BackgroundImagePath = Path.Combine(AppContext.BaseDirectory, "no-such-picture.png");
        var own = new BackgroundFill("#FF0000", "#0000FF", 0).Over(theme);
        var card = Card(new SlideContent("Aleluya", Theme: own));
        using var drawing = new SlideDrawing(card);

        Assert.IsType<LinearGradientBrush>(card.Layers.Background);
        Assert.Empty(card.Layers.Children.OfType<Image>());
        // Red on the left, blue on the right, as on the screen.
        var (lb, _, lr) = At(drawing, 4, 4);
        var (rb, _, rr) = At(drawing, 470, 4);
        Assert.True(lr > lb && rb > rr, $"left {lr},{lb} right {rr},{rb}");
    }

    /// <summary>
    /// The cost of a long list (review of 28k): a hidden card (a page of a
    /// presentation, a card of the next chapter) is not drawn; a new one is
    /// drawn when the computer is free, not while the grid is being built;
    /// one that shows what a card drawn before showed is drawn at once, so a
    /// grid made again does not blink. As WPF's SlideThumbnail.
    /// </summary>
    [AvaloniaFact]
    public void A_new_card_waits_for_a_free_moment_a_known_one_is_drawn_at_once_and_a_hidden_one_never()
    {
        var panel = new StackPanel();
        var window = new Window { Width = 480, Height = 600, Content = panel };
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var slide = new SlideContent("Una estrofa que ninguna tarjeta mostró " + Guid.NewGuid(), Theme: Theme());

        var hidden = Card(slide);
        hidden.IsVisible = false;
        panel.Children.Add(hidden);
        var fresh = Card(slide);
        panel.Children.Add(fresh);
        Assert.Empty(fresh.Layers.Children);

        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.NotEmpty(fresh.Layers.Children);
        Assert.Empty(hidden.Layers.Children);

        var again = Card(slide);
        panel.Children.Add(again);
        Assert.NotEmpty(again.Layers.Children);

        // Shown, the hidden one is drawn too.
        hidden.IsVisible = true;
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.NotEmpty(hidden.Layers.Children);
        window.Close();
    }

    [AvaloniaFact]
    public void A_transparent_theme_without_a_picture_shows_the_checkerboard()
    {
        var theme = Theme();
        theme.TransparentBackground = true;
        var card = Card(new SlideContent("Aleluya", Theme: theme));
        using var drawing = new SlideDrawing(card);

        Assert.IsType<DrawingBrush>(card.Layers.Background);
    }

    [AvaloniaFact]
    public void The_card_and_the_bar_of_a_sermon_go_behind_the_words()
    {
        var slide = new SlideContent("Amen", Theme: Theme(),
            Override: new SlideOverride(Fill: "#FF336699", Bar: "#FFE8B931", BarPlace: BarPlace.Left));
        var card = Card(slide);
        using var drawing = new SlideDrawing(card);

        var words = card.Layers.GetVisualDescendants().OfType<TextBlock>().Single();
        var border = words.GetVisualAncestors().OfType<Border>().First(b => b.Background is not null);
        var fill = Assert.IsType<SolidColorBrush>(border.Background);
        Assert.Equal(Color.Parse("#FF336699"), fill.Color);
        Assert.Equal(Color.Parse("#FFE8B931"), Assert.IsType<SolidColorBrush>(border.BorderBrush).Color);
        Assert.Equal(new Thickness(ThumbnailDecor.StrokeOf(words.FontSize), 0, 0, 0), border.BorderThickness);
        Assert.Equal(ThumbnailDecor.PaddingOf(words.FontSize, true, BarPlace.Left), border.Padding);
    }

    /// <summary>
    /// The screen dresses the words of a sermon as the card does (review of
    /// 28k): WPF's SlideView puts the card and its bar on the output too, the
    /// Mac drew them only on the cards of the grid.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(BarPlace.Left)]
    [InlineData(BarPlace.Under)]
    public void The_screen_draws_the_card_and_the_bar_of_a_sermon_as_the_card_does(BarPlace place)
    {
        var slide = new SlideContent("Amen", Theme: Theme(),
            Override: new SlideOverride(Fill: "#FF336699", Bar: "#FFE8B931", BarPlace: place));
        var view = new SlideView { AnimateTransitions = false, Slide = slide };
        using var drawing = new SlideDrawing(view);

        var card = view.FindControl<Border>("MainCard")!;
        var words = view.FindControl<TextBlock>("MainText")!;
        Assert.Equal(Color.Parse("#FF336699"), Assert.IsType<SolidColorBrush>(card.Background).Color);
        var rule = view.FindControl<Rectangle>("MainRule")!;
        if (place == BarPlace.Left)
        {
            Assert.Equal(new Thickness(ThumbnailDecor.StrokeOf(words.FontSize), 0, 0, 0), card.BorderThickness);
            Assert.False(rule.IsVisible);
        }
        else
        {
            Assert.Equal(new Thickness(0), card.BorderThickness);
            Assert.True(rule.IsVisible);
            Assert.Equal(ThumbnailDecor.StrokeOf(words.FontSize), rule.Height);
        }

        // A slide without a design of its own: no card, no rule, as before.
        view.Slide = new SlideContent("Amen", Theme: Theme());
        drawing.Settle();
        Assert.Null(card.Background);
        Assert.Equal(new Thickness(0), card.Padding);
        Assert.False(rule.IsVisible);
    }

    [AvaloniaFact]
    public void The_rule_under_the_words_is_as_wide_and_thick_as_in_wpf()
    {
        var slide = new SlideContent("Amen", Theme: Theme(),
            Override: new SlideOverride(Bar: "#FFE8B931", BarPlace: BarPlace.Under));
        var card = Card(slide);
        using var drawing = new SlideDrawing(card);

        var words = card.Layers.GetVisualDescendants().OfType<TextBlock>().Single();
        var rule = card.Layers.GetVisualDescendants().OfType<Rectangle>().Single();
        Assert.Equal(ThumbnailDecor.StrokeOf(words.FontSize), rule.Height);
        Assert.Equal(Math.Max(110, words.FontSize * 2.1), rule.Width);
    }

    [AvaloniaFact]
    public void An_extra_box_is_drawn_where_the_slide_puts_it()
    {
        var box = new SlideTextBox("Predicador", X: 100, Y: 200, Width: 600, Height: 120, FontSize: 40, Fill: "#FF112233");
        var slide = new SlideContent("Amen", Theme: Theme(), Override: new SlideOverride(Boxes: [box]));
        var card = Card(slide);
        using var drawing = new SlideDrawing(card);

        var holder = card.Layers.GetVisualDescendants().OfType<Border>()
            .Single(b => b.Width == 600 && b.Height == 120);
        Assert.Equal(100, Canvas.GetLeft(holder));
        Assert.Equal(200, Canvas.GetTop(holder));
        Assert.Equal(Color.Parse("#FF112233"), Assert.IsType<SolidColorBrush>(holder.Background).Color);
        Assert.Equal("Predicador", holder.GetVisualDescendants().OfType<TextBlock>().Single().Text);
    }

    [AvaloniaFact]
    public void The_caption_goes_in_its_corner_when_the_theme_shows_it()
    {
        var theme = Theme();
        theme.ShowCaption = true;
        var card = Card(new SlideContent("Aleluya", Caption: "Juan 3:16", Theme: theme));
        using var drawing = new SlideDrawing(card);

        Assert.Contains(card.Layers.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Juan 3:16");
    }

    // ── Lo que dice el código de WPF ─────────────────────────────

    [Fact]
    public void The_numbers_around_the_words_are_those_of_wpf()
    {
        var wpf = File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.App", "Controls", "SlideDecor.cs"));

        Assert.Contains("Math.Clamp(fontSize * 0.11, 6, 18)", wpf, StringComparison.Ordinal);
        Assert.Contains("new Thickness(fontSize * 0.5, fontSize * 0.16, fontSize * 0.5, fontSize * 0.2)", wpf, StringComparison.Ordinal);
        Assert.Contains("new Thickness(fontSize * 0.42, 0, 0, 0)", wpf, StringComparison.Ordinal);
        Assert.Contains("Width = Math.Max(110, fontSize * 2.1)", wpf, StringComparison.Ordinal);
        Assert.Contains("Margin = new Thickness(0, fontSize * 0.22, 0, 0)", wpf, StringComparison.Ordinal);
        Assert.Contains("new Thickness(size * 0.5, 0, size * 0.5, 0)", wpf, StringComparison.Ordinal);
        Assert.Contains("while (size > 16)", wpf, StringComparison.Ordinal);
        Assert.Contains("size = Math.Max(16, size * 0.94)", wpf, StringComparison.Ordinal);

        Assert.Equal(6, ThumbnailDecor.StrokeOf(10));
        Assert.Equal(18, ThumbnailDecor.StrokeOf(1000));
        Assert.Equal(new Thickness(50, 16, 50, 20), ThumbnailDecor.PaddingOf(100, true, BarPlace.None));
        Assert.Equal(new Thickness(42, 0, 0, 0), ThumbnailDecor.PaddingOf(100, false, BarPlace.Left));
    }

    [Fact]
    public void The_layers_of_the_card_go_in_the_order_of_wpf()
    {
        var wpf = File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.App", "Controls", "SlideThumbnail.cs"));
        var mac = File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.Desktop", "Controls", "SlideThumbnail.cs"));

        // In both: picture, then the veil (only over a background of its own), then the dimmer, then the words.
        foreach (var code in new[] { wpf, mac })
        {
            var picture = code.IndexOf("new Image { Source = picture", StringComparison.Ordinal);
            var veil = code.IndexOf("Backdrop is not null && ", StringComparison.Ordinal);
            var dimmer = code.IndexOf("theme.BackgroundDim > 0", StringComparison.Ordinal);
            var words = code.IndexOf("if (slide is null)", dimmer, StringComparison.Ordinal);
            Assert.True(picture > 0 && picture < veil && veil < dimmer && dimmer < words, $"{picture} {veil} {dimmer} {words}");
            Assert.Contains("VeilOpacity(BackdropBrightness) > 0.001", code, StringComparison.Ordinal);
            Assert.Contains("Math.Clamp(theme.BackgroundDim, 0, 1)", code, StringComparison.Ordinal);
            Assert.Contains(".DecodeToWidth(stream, 480)", mac, StringComparison.Ordinal);
        }

        Assert.Contains("DecodePixelWidth = 480", wpf, StringComparison.Ordinal);
        // The same checkerboard: 80×80 tiles, the two greys.
        foreach (var code in new[] { wpf, mac })
            Assert.Contains("0x19, 0x1C, 0x24", code, StringComparison.Ordinal);
        foreach (var code in new[] { wpf, mac })
            Assert.Contains("0x20, 0x24, 0x2E", code, StringComparison.Ordinal);
    }

    [Fact]
    public void The_marks_of_a_card_are_those_of_wpf()
    {
        var wpf = File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.App", "MainWindow.xaml"));
        var mac = File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.Desktop", "Controls", "SlidesBlock.axaml"));

        // Pointer over, keyboard focus, search match, current match, previewed, last projected, on the air.
        foreach (var colour in new[] { "#1A2030", "#5A6478", "#8A94A8", "#B8932A", "#E8B931", "#2A2818", "#7A4048", "#E6262D3D" })
        {
            Assert.Contains(colour, wpf, StringComparison.Ordinal);
            Assert.Contains(colour, mac, StringComparison.Ordinal);
        }

        // The card holds the thumbnail with a pixel of margin and the label in the corner.
        Assert.Contains("BorderThickness=\"1\" Padding=\"1\"", wpf, StringComparison.Ordinal);
        Assert.Contains("<Setter Property=\"Padding\" Value=\"1\"/>", mac, StringComparison.Ordinal);
        Assert.Contains("Margin=\"0,0,3,3\" Padding=\"5,1\"", wpf, StringComparison.Ordinal);
        Assert.Contains("Margin=\"0,0,3,3\" Padding=\"5,1\"", mac, StringComparison.Ordinal);
        // The jump cards (the previous and next chapter) are only text.
        Assert.Contains("Margin=\"9\"", mac, StringComparison.Ordinal);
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
