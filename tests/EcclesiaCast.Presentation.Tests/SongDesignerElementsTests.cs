using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// Pictures, shapes and saved arrangements in the designer (batch 28ab): what
/// WPF's SongDesignerWindow.Elements.cs does, done by the shared view model.
/// </summary>
public sealed class SongDesignerElementsTests
{
    private static readonly SlideTheme Theme = new()
    {
        FontFamily = "Segoe UI", MaxFontSize = 92, MarginHorizontal = 110, MarginVertical = 80, TextColor = "#FFFFFF",
    };

    private static Song Three() => new()
    {
        Title = "Cántico",
        Sections =
        [
            new SongSection { Label = "Verso 1", Order = 0, Text = "Uno" },
            new SongSection { Label = "Coro", Order = 1, Text = "Dos" },
            new SongSection { Label = "Verso 2", Order = 2, Text = "Tres" },
        ],
    };

    private static SongDesignerViewModel New(Song song, SlideTheme? theme = null)
    {
        var vm = new SongDesignerViewModel(song, theme ?? Theme, new FixedColorPicker(null), new NoFonts());
        vm.SelectSlide(0);
        return vm;
    }

    private static SlideElementForm Form(string? color = "#112233", string? card = null, string? border = "#445566") =>
        new(color, OpacityPercent: 40, Corner: 25, Thickness: 12, Behind: false, HasCard: card is not null, CardFill: card,
            HasShadow: true, ShadowPercent: 30, ShadowDistance: 5, ShadowBlur: 7, HasBorder: true, BorderWidth: 9, BorderColor: border);

    [Fact]
    public void Each_new_shape_is_chosen_named_and_never_on_top_of_another_nor_off_the_slide()
    {
        var vm = New(Three());
        for (var i = 0; i < 40; i++)
            vm.AddElement(0, SlideElement.Fresh(ElementKind.Rectangle));

        var elements = vm.OverrideOf(0)!.FreeElements;
        Assert.Equal(39, vm.SelectedBox);
        Assert.Equal((600, 380), (elements[1].X, elements[1].Y));
        Assert.Equal(40, elements.Select(e => (e.X, e.Y)).Distinct().Count());
        Assert.All(elements, e => Assert.True(e.X >= 0 && e.Y >= 0 && e.X + e.Width <= 1920 && e.Y + e.Height <= 1080));
        Assert.Equal(["Rectángulo", "Rectángulo 2"], vm.BoxNames(0).Skip(1).Take(2));
    }

    [Fact]
    public void A_picture_or_a_shape_has_no_words_nor_lettering()
    {
        var vm = New(Three());
        vm.AddElement(0, SlideElement.Fresh(ElementKind.Circle));
        var before = vm.OverrideOf(0)!;

        Assert.False(vm.CanWrite(0));
        Assert.False(vm.FontDiffers(0, "Georgia"));
        Assert.False(vm.EmphasisFontDiffers(0, "Georgia"));
        Assert.False(vm.CommitEdit(0, "otra cosa"));
        Assert.Same(before, vm.OverrideOf(0));
        Assert.Equal("Uno", vm.BuildSlide(0).MainText);
    }

    [Fact]
    public void The_section_writes_every_setting_and_keeps_a_colour_half_typed()
    {
        var vm = New(Three());
        vm.AddElement(0, SlideElement.Fresh(ElementKind.Rounded));
        Assert.True(vm.ApplyElement(0, Form()));
        var element = vm.ChosenElement(0)!;
        Assert.Equal(("#112233", 0.4, 25, 12, false), (element.Color, element.Opacity, element.Corner, element.Thickness, element.Behind));
        Assert.Equal(new ElementShadow(0.3, 5, 7), element.Shadow);
        Assert.Equal(new ElementBorder(9, "#445566"), element.Border);

        vm.ApplyElement(0, Form(color: null, border: null));
        Assert.Equal(element, vm.ChosenElement(0));

        var panel = vm.ElementPanel(0)!;
        Assert.Equal((40, 25, 30), (panel.OpacityPercent, panel.Corner, panel.ShadowPercent));
    }

    [Fact]
    public void A_box_has_a_card_a_code_keeps_its_ground_and_the_words_have_no_section()
    {
        var vm = New(Three());
        Assert.Null(vm.ElementPanel(0));
        Assert.False(vm.ApplyElement(0, Form()));

        vm.AddTextBox(0);
        vm.ApplyElement(0, Form(card: "#80FF0000"));
        var box = vm.OverrideOf(0)!.TextBoxes[0];
        Assert.Equal("#80FF0000", box.Fill);
        Assert.Equal(new ElementBorder(9, "#445566"), box.Border);
        vm.ApplyElement(0, Form() with { HasCard = true });
        Assert.Equal("#80FF0000", vm.OverrideOf(0)!.TextBoxes[0].Fill);
        vm.ApplyElement(0, Form());
        Assert.Null(vm.OverrideOf(0)!.TextBoxes[0].Fill);

        var song = Three();
        song.Sections[0].SetOverride(new SlideOverride { Boxes = [new SlideTextBox("https://a.org", 0, 0, 400, 400, Qr: true, Fill: "#FFFFFF")] });
        vm = New(song);
        vm.SelectedBox = 0;
        vm.ApplyElement(0, Form());
        Assert.Equal("#FFFFFF", vm.OverrideOf(0)!.TextBoxes[0].Fill);
        Assert.NotNull(vm.OverrideOf(0)!.TextBoxes[0].Shadow);
    }

    [Fact]
    public void Order_buttons_look_at_the_neighbours_of_the_same_sort()
    {
        var vm = New(Three());
        vm.AddTextBox(0);
        vm.AddElement(0, SlideElement.Fresh(ElementKind.Circle));
        vm.AddElement(0, SlideElement.Fresh(ElementKind.Line));

        Assert.Equal((true, false, true), vm.BoxButtons(1, 2));
        Assert.True(vm.MoveBoxOrder(0, -1));
        Assert.Equal((true, true, false), vm.BoxButtons(1, 2));
        Assert.Equal([ElementKind.Line, ElementKind.Circle], vm.OverrideOf(0)!.FreeElements.Select(e => e.Kind));
        Assert.Equal(ElementKind.Line, vm.ChosenElement(0)!.Kind);
        Assert.False(vm.MoveBoxOrder(0, -1));

        Assert.True(vm.RemoveTextBox(0));
        Assert.Equal(-1, vm.SelectedBox);
        Assert.Single(vm.OverrideOf(0)!.TextBoxes);
        vm.SelectedBox = 1;
        vm.RemoveTextBox(0);
        Assert.Null(vm.OverrideOf(0)!.Elements);
    }

    [Theory]
    [InlineData("SE")]
    [InlineData("NW")]
    [InlineData("N")]
    [InlineData("W")]
    public void A_picture_pulled_from_a_handle_keeps_its_proportion_and_stays_on_the_slide(string handle)
    {
        var vm = New(Three());
        vm.AddElement(0, SlideElement.Picture(new string('a', 32) + ".png", 800, 400));
        for (var i = 0; i < 60; i++)
        {
            var box = vm.PreviewBox(vm.OverrideOf(0)!);
            var out_ = handle is "SE" ? 17 : -17;
            vm.CommitBox(0, vm.ResizeChosen(0, box, handle, out_, handle is "W" ? 0 : out_ / 3.0));
            var e = vm.ChosenElement(0)!;
            Assert.Equal(2, e.Width / e.Height, 2);
            Assert.True(e.X >= 0 && e.Y >= 0 && e.X + e.Width <= 1920.5 && e.Y + e.Height <= 1080.5, e.ToString());
        }
    }

    [Fact]
    public void Typed_numbers_leave_a_thin_line_thin_and_a_picture_in_proportion()
    {
        var vm = New(Three());
        vm.AddElement(0, SlideElement.Fresh(ElementKind.Line));
        vm.CommitBox(0, vm.TypedChosen(0, vm.PreviewBox(vm.OverrideOf(0)!), 100, 700, 800, 40));
        Assert.Equal((100, 700, 800, 40), Rect(vm));

        vm.AddElement(0, SlideElement.Picture(new string('a', 32) + ".png", 800, 200));
        foreach (var typed in new[] { 4d, 40, 400 }) // as «400» is typed, digit by digit
        {
            var (x, y, _, h) = Rect(vm);
            vm.CommitBox(0, vm.TypedChosen(0, vm.PreviewBox(vm.OverrideOf(0)!), x, y, typed, Math.Max(1, Math.Round(h))));
        }

        Assert.Equal((560, 440, 400, 100), Rect(vm));
        vm.CommitBox(0, vm.PercentChosen(0, vm.PreviewBox(vm.OverrideOf(0)!), 50));
        Assert.Equal((960, 240), (Rect(vm).W, Rect(vm).H));
        Assert.Equal(700, vm.OverrideOf(0)!.FreeElements[0].Y);
    }

    private static (double X, double Y, double W, double H) Rect(SongDesignerViewModel vm)
    {
        var e = vm.ChosenElement(0)!;
        return (e.X, e.Y, e.Width, e.Height);
    }

    [Fact]
    public void A_line_turns_around_its_middle_and_only_a_line()
    {
        var vm = New(Three());
        vm.AddElement(0, SlideElement.Fresh(ElementKind.Circle));
        Assert.False(vm.TurnLine(0));
        vm.AddElement(0, new SlideElement(ElementKind.Line, 0, 1040, 1920, 40));
        Assert.True(vm.TurnLine(0));
        Assert.Equal((940, 0, 40, 1080), Rect(vm));
    }

    [Fact]
    public void Repeating_reaches_every_slide_once_and_survives_apply_to_all_and_reset()
    {
        var song = Three();
        var vm = New(song);
        vm.AddElement(0, SlideElement.Fresh(ElementKind.Line));
        var line = vm.ChosenElement(0)!;

        Assert.Equal(2, vm.RepeatElement(0));
        Assert.Equal(0, vm.RepeatElement(0));

        vm.SelectSlide(1);
        vm.AddElement(1, SlideElement.Fresh(ElementKind.Circle));
        vm.SelectSlide(0);
        vm.ApplyToAll(0);
        vm.ResetSlide(2);
        vm.Save();

        Assert.Equal([1, 2, 1], song.Sections.Select(s => s.GetOverride()!.FreeElements.Count));
        Assert.All(song.Sections, s => Assert.Equal(line, s.GetOverride()!.FreeElements[0]));
    }

    [Fact]
    public void An_arrangement_is_saved_put_on_another_slide_and_says_when_it_would_take_elements_away()
    {
        OwnSlideLayoutSettings.Load(new Store());
        try
        {
            var vm = New(Three());
            Assert.False(Assert.Single(SongDesignerViewModel.LayoutMenu(_ => { }, _ => { })).IsEnabled);

            vm.AddElement(0, SlideElement.Fresh(ElementKind.Circle));
            var layout = vm.SaveLayout(0, "Marco", () => throw new InvalidOperationException("not asked"))!;
            Assert.Null(vm.SaveLayout(0, "marco", () => null)); // the question closed
            Assert.Equal("Marco 2", vm.SaveLayout(0, "marco", () => false)!.Name.Replace("marco", "Marco"));
            vm.SelectSlide(1);
            Assert.False(vm.LayoutTakesElements(1, layout));
            vm.ApplyLayout(1, layout);
            Assert.Equal(-1, vm.SelectedBox);
            Assert.Equal(ElementKind.Circle, Assert.Single(vm.OverrideOf(1)!.FreeElements).Kind);
            Assert.Equal("Dos", vm.BuildSlide(1).MainText);
            Assert.False(vm.LayoutTakesElements(1, layout));

            vm.AddElement(1, SlideElement.Fresh(ElementKind.Line));
            Assert.True(vm.LayoutTakesElements(1, layout));

            var rows = SongDesignerViewModel.LayoutMenu(_ => { }, l => OwnSlideLayoutSettings.Current!.Delete(l.Name));
            Assert.Equal(4, rows.Count);
            rows[3].Rows![0].Click!();
            Assert.False(OwnSlideLayoutSettings.Current!.Has("Marco"));
        }
        finally
        {
            OwnSlideLayoutSettings.Load(new Store());
        }
    }

    private sealed class Store : ISettingsStore
    {
        private readonly Dictionary<string, string> _values = [];

        public string? Get(string key) => _values.GetValueOrDefault(key);

        public void Set(string key, string value) => _values[key] = value;
    }

    [Fact]
    public void Putting_an_arrangement_keeps_every_box_with_words_and_every_code()
    {
        var code = new SlideTextBox("https://a.org", 0, 0, 300, 300, Qr: true, Fill: "#FFFFFF");
        var note = SlideTextBox.Fresh("Domingo 10 h");
        SlideOverride Put(SlideTextBox[] own, params SlideTextBox[] places)
        {
            var song = Three();
            song.Sections[0].SetOverride(new SlideOverride(Boxes: own, BackgroundMediaId: 5));
            var vm = New(song);
            vm.ApplyLayout(0, new SlideLayout("x", new SlideOverride(0, 0, 900, 500, Boxes: places)));
            return vm.OverrideOf(0)!;
        }

        var text = SlideTextBox.Fresh("Muestra") with { X = 500 };
        var other = code with { Text = "https://muestra.org", X = 900 };

        Assert.Equal([text, code], Put([code], text).TextBoxes);
        Assert.Equal([text, other with { Text = code.Text }], Put([code], text, other).TextBoxes);
        Assert.Equal([text with { Text = note.Text }, other with { Text = code.Text }], Put([code, note], text, other).TextBoxes);
        Assert.Equal([other, note], Put([note], other).TextBoxes);
        Assert.Equal(5, Put([note], other).BackgroundMediaId);
    }

    [Fact]
    public void A_small_logo_does_not_jump_when_its_handle_is_touched()
    {
        var vm = New(Three());
        vm.AddElement(0, SlideElement.Picture(new string('a', 32) + ".png", 60, 30));
        vm.CommitBox(0, vm.ResizeChosen(0, vm.PreviewBox(vm.OverrideOf(0)!), "SE", 1, 0));
        Assert.Equal((62, 31), (Rect(vm).W, Rect(vm).H));

        vm.AddElement(0, SlideElement.Fresh(ElementKind.Line));
        vm.CommitBox(0, vm.ResizeChosen(0, vm.PreviewBox(vm.OverrideOf(0)!), "SE", 5, 0));
        Assert.Equal((810, 40), (Rect(vm).W, Rect(vm).H));
        vm.CommitBox(0, vm.ResizeChosen(0, vm.PreviewBox(vm.OverrideOf(0)!), "SE", -900, -900));
        Assert.Equal((20, 20), (Rect(vm).W, Rect(vm).H));

        // A box of text keeps the smallest size it always had.
        vm.AddTextBox(0);
        vm.CommitBox(0, vm.ResizeChosen(0, vm.PreviewBox(vm.OverrideOf(0)!), "SE", -900, -900));
        Assert.Equal((120, 80), (vm.OverrideOf(0)!.TextBoxes[0].Width, vm.OverrideOf(0)!.TextBoxes[0].Height));
    }

    [Fact]
    public void The_name_of_a_design_is_one_line_not_too_long_and_never_empty()
    {
        Assert.Equal("Mi diseño", SongDesignerViewModel.LayoutName(" \n "));
        Assert.Equal("a b", SongDesignerViewModel.LayoutName(" a\r\n b "));
        Assert.Equal(60, SongDesignerViewModel.LayoutName(new string('x', 500)).Length);
        Assert.Equal(59, SongDesignerViewModel.LayoutName(new string('x', 59) + "🎵🎵").Length);
    }
}
