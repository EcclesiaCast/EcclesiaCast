using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Core.Tests.Songs;

/// <summary>What is put on a slide by hand is not format: no change of look takes it away.</summary>
public class SlideKeepingTests
{
    private static readonly SlideElement Circle = new(ElementKind.Circle, 10, 20, 300, 300);

    private static SlideTextBox Box(string text, bool qr = false) => new(text, 100, 100, 600, 200, Qr: qr);

    private static SlideVerses Verses(VerseLook look, int first = 16, int last = 16) =>
        new("p1", 43, "Juan", 3, first, last) { Look = look };

    private static string Texts(SlideOverride? over) => string.Join('|', over!.TextBoxes.Select(b => b.Text));

    private static void AssertDecorated(SlideOverride? over)
    {
        Assert.Equal(7, over!.BackgroundMediaId);
        Assert.Equal(ElementKind.Circle, Assert.Single(over.FreeElements).Kind);
    }

    [Theory]
    [InlineData("Puntos", null)]
    [InlineData("Versículo", VerseLook.Sermon)]
    [InlineData("Versículo", VerseLook.Bible)]
    public void Resetting_a_sermon_slide_keeps_its_pictures_and_its_background(string label, VerseLook? look)
    {
        var current = new SlideOverride(TextColor: "#FF0000", BackgroundMediaId: 7, Elements: [Circle],
            Verses: look is { } l ? Verses(l) : null);

        var restored = SermonSlides.Restore(label, current, "#FFFFFF");

        Assert.NotEqual("#FF0000", restored!.TextColor);
        AssertDecorated(restored);
    }

    [Fact]
    public void Resetting_a_verse_in_the_Bibles_look_keeps_the_boxes_put_by_hand()
    {
        var current = new SlideOverride(Verses: Verses(VerseLook.Bible), Boxes: [Box("Nota"), Box("https://a.example", qr: true)]);

        Assert.Equal("Nota|https://a.example", Texts(SermonSlides.Restore("Versículo", current, "#FFFFFF")));
    }

    [Fact]
    public void Another_look_and_back_keeps_the_background_and_the_boxes_put_by_hand()
    {
        var sermon = new SlideOverride(Verses: Verses(VerseLook.Sermon), Boxes: [Box("Juan 3:16 (mía)"), Box("Nota")],
            BackgroundMediaId: 7, Elements: [Circle]);

        var bible = SermonVerses.Relook(sermon, VerseLook.Bible, "#FFFFFF");
        Assert.Equal("Nota", Texts(bible));
        AssertDecorated(bible);

        var back = SermonVerses.Relook(bible, VerseLook.Sermon, "#FFFFFF");
        Assert.Equal("Juan 3:16|Nota", Texts(back));
        AssertDecorated(back);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_pasted_format_never_turns_words_into_a_code(bool sourceIsCode)
    {
        var source = new SlideOverride(Boxes: [Box("ejemplo", sourceIsCode)]);
        var target = new SlideOverride(Boxes: [Box("lo mío", !sourceIsCode)]);

        var box = Assert.Single(SlideFormats.CopyFormat(source, target)!.TextBoxes);

        Assert.Equal(("lo mío", !sourceIsCode), (box.Text, box.Qr));
    }

    [Fact]
    public void A_pasted_format_of_the_Bibles_look_keeps_the_boxes_put_by_hand()
    {
        var source = new SlideOverride(Verses: Verses(VerseLook.Bible));
        var target = new SlideOverride(Verses: Verses(VerseLook.Sermon), Boxes: [Box("Juan 3:16"), Box("Nota")]);

        Assert.Equal("Nota", Texts(SlideFormats.CopyFormat(source, target)));
    }

    [Fact]
    public void Pasting_between_looks_does_not_mix_the_reference_with_a_box_put_by_hand()
    {
        var inBible = new SlideOverride(Verses: Verses(VerseLook.Bible), Boxes: [Box("Nota")]);
        var inSermon = new SlideOverride(Verses: Verses(VerseLook.Sermon), Boxes: [Box("Juan 3:16"), Box("Otra")]);

        Assert.Equal("Otra", Texts(SlideFormats.CopyFormat(inBible, inSermon)));
        Assert.Equal("Juan 3:16|Nota", Texts(SlideFormats.CopyFormat(inSermon, inBible)));
    }

    /// <summary>A code put before the reference: the reference takes the letter of the reference, not the place of the code.</summary>
    [Fact]
    public void The_reference_is_found_after_a_code_when_pasting_and_resetting()
    {
        var code = new SlideTextBox("https://a.example", 0, 0, 300, 300, Qr: true, Fill: "#FFFFFF");
        var source = new SlideOverride(Verses: Verses(VerseLook.Sermon), Boxes: [code, Box("Juan 1:1") with { X = 50 }]);

        foreach (var target in new[]
                 {
                     new SlideOverride(Verses: Verses(VerseLook.Bible)),
                     new SlideOverride(Verses: Verses(VerseLook.Sermon), Boxes: [Box("Juan 3:16")]),
                 })
        {
            var reference = Assert.Single(SlideFormats.CopyFormat(source, target)!.TextBoxes);
            Assert.Equal(("Juan 3:16", 50.0, false, null), (reference.Text, reference.X, reference.Qr, reference.Fill));
        }

        var restored = SermonSlides.Restore("Versículo", source, "#FFFFFF")!;
        Assert.Equal("Juan 1:1|https://a.example", Texts(restored));
        Assert.Equal([false, true], restored.TextBoxes.Select(b => b.Qr));
    }

    /// <summary>In the Bible's look the reference is the caption: a box with it too would show it twice.</summary>
    [Theory]
    [InlineData("Nota")]
    [InlineData("Nota|Otra nota")]
    [InlineData("qr:https://b.example")]
    public void The_reference_never_shows_twice_after_pasting_the_Bibles_look(string onSource)
    {
        SlideOverride With(VerseLook look, string boxes) => new(Verses: Verses(look),
            Boxes: [.. boxes.Split('|').Select(t => Box(t.Replace("qr:", ""), t.StartsWith("qr:")))]);
        var source = With(VerseLook.Bible, onSource);

        foreach (var (target, left) in new[]
                 {
                     ("Juan 3:16", ""), ("Juan 3:16|Mía", "Mía"), ("Juan 3:16 (mía)|Mía|qr:https://a.example", "Mía|https://a.example"),
                     ("qr:https://a.example|Juan 3:16", "https://a.example"), ("qr:https://a.example", "https://a.example"),
                 })
        {
            var pasted = SlideFormats.CopyFormat(source, With(VerseLook.Sermon, target));
            Assert.Equal(left, Texts(pasted));
            Assert.Equal("Juan 3:16", SermonVerses.CaptionOf(pasted, showVersion: false));

            Assert.Equal(left, Texts(SermonVerses.Relook(With(VerseLook.Sermon, target), VerseLook.Bible, "#FFFFFF")));
        }
    }

    [Fact]
    public void Each_new_slide_of_a_passage_takes_what_was_on_its_verses()
    {
        SlideOverride Old(int verse, string note, SlideElement? element, int? background) => new(
            Verses: Verses(VerseLook.Sermon, verse, verse), Boxes: [Box($"Juan 3:{verse}"), Box(note)],
            Elements: element is null ? null : [element], BackgroundMediaId: background);
        SongSection New(int first, int last)
        {
            var slide = new SongSection { Label = "Versículo" };
            slide.SetOverride(new SlideOverride(Verses: Verses(VerseLook.Sermon, first, last), Boxes: [Box("ref")]));
            return slide;
        }

        var square = Circle with { Kind = ElementKind.Rectangle };
        var slides = new[] { New(16, 17), New(18, 19) };
        SermonVerses.CarryOver([Old(16, "a", null, null), Old(17, "b", Circle, 7), Old(18, "c", square, 9)], slides);

        var one = slides[0].GetOverride()!;
        var two = slides[1].GetOverride()!;
        Assert.Equal("ref|a|b", Texts(one));
        AssertDecorated(one);
        Assert.Equal("ref|c", Texts(two));
        Assert.Equal((9, ElementKind.Rectangle), (two.BackgroundMediaId!.Value, Assert.Single(two.FreeElements).Kind));
    }

    /// <summary>From 16-18 to 17-20: the slide of the 16 goes, and what only it had is said before.</summary>
    [Fact]
    public void What_would_go_with_a_verse_left_outside_is_said()
    {
        var code = Box("https://a.example", qr: true);
        SlideOverride Old(int verse, params SlideTextBox[] boxes) =>
            new(Verses: Verses(VerseLook.Sermon, verse, verse), Boxes: [Box($"Juan 3:{verse}"), .. boxes]);
        var john = new Core.Bible.BibleReference(43, 3, 17, 20);

        var lost = SermonVerses.LostBy([Old(16, code), Old(17), Old(18)], john)!;
        Assert.Equal(("16", true, false, false), (lost.Verses, lost.Qr, lost.Boxes, lost.Elements));

        lost = SermonVerses.LostBy([Old(16, Box("Nota")) with { Elements = [Circle] }, Old(17, code)], john)!;
        Assert.Equal(("16", false, true, true), (lost.Verses, lost.Qr, lost.Boxes, lost.Elements));

        // Of several slides, all are said.
        lost = SermonVerses.LostBy([Old(15, code), Old(16, Box("Nota")), Old(17)], john)!;
        Assert.Equal(("15, 16", true, true, false), (lost.Verses, lost.Qr, lost.Boxes, lost.Elements));

        // On one that stays too, nothing by hand, or nothing left out: nothing is lost.
        Assert.Null(SermonVerses.LostBy([Old(16, code), Old(17, code), Old(18)], john));
        Assert.Null(SermonVerses.LostBy([Old(16), Old(17, code)], john));
        Assert.Null(SermonVerses.LostBy([Old(17, code), Old(18)], john));
        // Another passage altogether: each slide gives it to the one in its place.
        Assert.Null(SermonVerses.LostBy([Old(1, code), Old(2)], john));
    }

    [Fact]
    public void Another_passage_keeps_the_boxes_of_the_first_slide()
    {
        var slide = new SongSection { Label = "Versículo" };
        slide.SetOverride(new SlideOverride(Verses: Verses(VerseLook.Sermon, 1, 1), Boxes: [Box("ref")]));

        SermonVerses.CarryOver([new SlideOverride(Verses: Verses(VerseLook.Sermon), Boxes: [Box("Juan 3:16"), Box("Nota")])], [slide]);

        Assert.Equal("ref|Nota", Texts(slide.GetOverride()));
    }

    /// <summary>Another passage altogether: what each slide had goes to the one in its place, and the last takes the rest.</summary>
    [Theory]
    [InlineData(1, "ref|a|b|c", "7")]
    [InlineData(2, "ref|a / ref|b|c", "- 7")]
    [InlineData(3, "ref|a / ref|b / ref|c", "- 7 9")]
    [InlineData(4, "ref|a / ref|b / ref|c / ref", "- 7 9 -")]
    public void Another_passage_loses_nothing_put_on_any_slide(int count, string texts, string backgrounds)
    {
        var code = Box("https://a.example", qr: true);
        SlideOverride Old(int verse, string text, int? background) =>
            new(Verses: Verses(VerseLook.Sermon, verse, verse), Boxes: [Box("ref"), Box(text), code], BackgroundMediaId: background, Elements: [Circle]);
        var slides = Enumerable.Range(1, count).Select(verse =>
        {
            var slide = new SongSection { Label = "Versículo" };
            slide.SetOverride(new SlideOverride(Verses: Verses(VerseLook.Sermon, verse, verse), Boxes: [Box("ref")]));
            return slide;
        }).ToList();

        SermonVerses.CarryOver([Old(16, "a", null), Old(17, "b", 7), Old(18, "c", 9)], slides);

        var made = slides.Select(s => s.GetOverride()!).ToList();
        Assert.Equal(texts, string.Join(" / ", made.Select(o => string.Join('|', o.TextBoxes.Where(b => !b.Qr).Select(b => b.Text)))));
        Assert.Equal(backgrounds, string.Join(' ', made.Select(o => o.BackgroundMediaId?.ToString() ?? "-")));
        // The same code and the same shape on all of them: once on each slide.
        Assert.All(made.Take(3), o => Assert.Equal(code, Assert.Single(o.TextBoxes, b => b.Qr)));
        Assert.All(made.Take(3), o => Assert.Single(o.FreeElements));
    }

    /// <summary>With as many verses a slide as before, other verses of the chapter are another passage too.</summary>
    [Theory]
    [InlineData(20, 21, true)]  // none of the old ones
    [InlineData(17, 20, false)] // 17 stays
    [InlineData(16, 17, false)] // nothing changes
    public void A_passage_with_none_of_its_verses_left_is_made_again(int first, int last, bool replaced)
    {
        SlideOverride?[] slides =
        [
            new SlideOverride(Verses: Verses(VerseLook.Sermon, 16, 16), Boxes: [Box("Juan 3:16")]),
            new SlideOverride(Verses: Verses(VerseLook.Sermon, 17, 17), Boxes: [Box("Juan 3:17")]),
        ];
        var passage = Assert.Single(SermonVerses.Passages(slides));

        var edit = SermonVerses.Reshape(passage, slides, new BibleReference(43, 3, first, last))!;

        Assert.Equal(replaced, edit.Replaces(passage));
    }

    [Fact]
    public void A_passage_put_on_a_slide_waiting_for_it_keeps_what_the_slide_had()
    {
        var waiting = new SlideOverride(Boxes: [Box("Juan 3:16"), Box("Nota"), Box("https://a.example", qr: true)],
            BackgroundMediaId: 7, Elements: [Circle]);
        var made = new SlideOverride(Verses: Verses(VerseLook.Sermon), Boxes: [Box("Juan 3:16")]);

        var put = SermonVerses.InPlaceOf(waiting, made);

        Assert.Equal("Juan 3:16|Nota|https://a.example", Texts(put));
        Assert.NotNull(put!.Verses);
        AssertDecorated(put);
    }

    private sealed class Settings : EcclesiaCast.Core.Abstractions.ISettingsStore
    {
        private readonly Dictionary<string, string> _values = [];
        public string? Get(string key) => _values.GetValueOrDefault(key);
        public void Set(string key, string value) => _values[key] = value;
    }

    [Theory]
    [InlineData(null, "Mío")] // Esc
    [InlineData(true, "Mío")]
    [InlineData(false, "Mío|Mío 2")]
    public void A_name_already_used_is_saved_only_with_an_answer(bool? answer, string names)
    {
        var layouts = new OwnSlideLayouts(new Settings());
        layouts.Add(new SlideOverride(TextColor: "#111111"), "Mío", () => throw new InvalidOperationException("not asked"));

        var saved = layouts.Add(new SlideOverride(TextColor: "#222222"), "Mío", () => answer);

        Assert.Equal(answer is null, saved is null);
        Assert.Equal(names, string.Join('|', layouts.All.Select(l => l.Name)));
        Assert.Equal(answer == true ? "#222222" : "#111111", layouts.All[0].Look.TextColor);
    }

    [Fact]
    public void A_saved_design_puts_each_text_in_a_place_of_its_sort()
    {
        var layout = new SlideOverride(Boxes: [Box("https://muestra.example", qr: true), Box("Título de muestra")]);
        var slide = new SlideOverride(Boxes: [Box("Mi aviso"), Box("https://mio.example", qr: true)]);

        var put = OwnSlideLayouts.Apply(layout, slide);

        Assert.Equal("https://mio.example|Mi aviso", Texts(put));
        Assert.Equal([true, false], put.TextBoxes.Select(b => b.Qr));
    }

    [Fact]
    public void A_saved_design_with_no_place_for_a_text_leaves_its_box()
    {
        var layout = new SlideOverride(Boxes: [Box("https://muestra.example", qr: true)]);

        var put = OwnSlideLayouts.Apply(layout, new SlideOverride(Boxes: [Box("Mi aviso")]));

        Assert.Equal("https://muestra.example|Mi aviso", Texts(put));
    }
}
