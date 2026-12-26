using System.Text.RegularExpressions;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// The Bible verses of a sermon in the song designer, and the slide list's
/// Duplicar / Eliminar / moving / copying a format (tanda 28n-bis): what WPF's
/// designer does (SongDesignerWindow.Verses.cs and SlideList.cs), done by the
/// shared view model the Avalonia window uses. Everything in memory, no clock.
/// </summary>
[Collection("ViewModels")]
public sealed class SongDesignerVersesTests : IDisposable
{
    private static readonly SlideTheme Theme = new()
    {
        FontFamily = "Segoe UI",
        MaxFontSize = 92,
        MarginHorizontal = 110,
        MarginVertical = 80,
        TextColor = "#FFFFFF",
    };

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"ecclesiacast-test-{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        foreach (var file in new[] { _path, _path + "-wal", _path + "-shm" })
        {
            try { File.Delete(file); } catch (IOException) { }
        }
    }

    /// <summary>A Bible of one book («Juan», 43) whose chapters have 36 verses, each saying its own number.</summary>
    private static IReadOnlyList<BibleVerseResult> Verses(BibleReference r, string version = "RVR")
    {
        var from = r.VerseStart ?? 1;
        var to = Math.Min(36, r.VerseEnd ?? r.VerseStart ?? 36);
        return [.. Enumerable.Range(from, Math.Max(0, to - from + 1))
            .Select(v => new BibleVerseResult(r.BookNumber, "Juan", r.Chapter, v, $"{version} {r.Chapter}:{v}"))];
    }

    private static BibleReference? Read(string text)
    {
        var m = Regex.Match(text.Trim(), @"^Juan (\d+):(\d+)(?:-(\d+))?$");
        return m.Success
            ? new BibleReference(43, int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value),
                m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : int.Parse(m.Groups[2].Value))
            : null;
    }

    /// <summary>What the next questions of «Versículos de la Biblia…» answer, in order; null cancels.</summary>
    private sealed class Asker(params VersesRequest?[] answers)
    {
        private readonly Queue<VersesRequest?> _answers = new(answers);

        public List<(string Title, string Message, VersesRequest Start, bool Options)> Asked { get; } = [];

        public VersesRequest? Ask(string title, string message, VersesRequest start, bool options)
        {
            Asked.Add((title, message, start, options));
            return _answers.Count > 0 ? _answers.Dequeue() : null;
        }
    }

    private static SermonLook Look(Asker asker, bool bible = true) => new()
    {
        Choices = _ => [],
        ChooseLook = _ => null,
        EditTheme = _ => Theme,
        BibleTheme = new SlideTheme { Name = "Biblia", FontFamily = "Georgia", TextColor = "#EEEEEE" },
        Version = "RVR",
        AskVerses = bible ? asker.Ask : null,
        ReadPassage = bible ? Read : null,
        GetVerses = bible ? r => Verses(r) : null,
        GetVersesIn = bible ? (r, version) => version == "NTV" ? Verses(r, "NTV") : [] : null,
    };

    private static SongSection Made(SermonFormat format, string? title = null) =>
        SermonSlides.Create(format, Theme.TextColor, title);

    private static Song Sermon(params SongSection[] sections) =>
        new() { Title = "La gracia", IsSermon = true, Sections = [.. sections] };

    private static SongDesignerViewModel New(Song song, Asker asker, bool bible = true) =>
        new(song, Theme, new FixedColorPicker("#123456"), new NoFonts(), Look(asker, bible));

    private static SongDesignerViewModel Plain(Song song) =>
        new(song, Theme, new FixedColorPicker("#123456"), new NoFonts());

    private static Song TwoSlides() =>
        Sermon(Made(SermonFormat.Title, "La gracia"), Made(SermonFormat.TitleAndPoints));

    private static string Json(SlideOverride? over) => System.Text.Json.JsonSerializer.Serialize(over);

    // ── Agregar pasaje ───────────────────────────────────────────

    [Fact]
    public void Adding_a_passage_puts_one_slide_per_verse_after_the_chosen_one_and_chooses_the_first()
    {
        var asker = new Asker(new VersesRequest("Juan 3:16-18"));
        var vm = New(TwoSlides(), asker);

        var change = vm.AddPassage(0);

        Assert.NotNull(change);
        Assert.Equal(1, change.Selected);
        Assert.Equal(5, vm.SlideCount);
        Assert.Equal(["Título", "Versículo", "Versículo", "Versículo", "Puntos"],
            Enumerable.Range(0, vm.SlideCount).Select(vm.SlideLabel));
        Assert.Equal("RVR 3:16", vm.BuildSlide(1).MainText);
        Assert.Equal(change.PassageKey, vm.OverrideOf(1)!.Verses!.Passage);
        Assert.Equal(1, change.PassageSlide);
        // WPF's question: its title, its message, with the options.
        var (title, message, start, options) = Assert.Single(asker.Asked);
        Assert.Equal("Versículos de la Biblia", title);
        Assert.Equal("Pasaje (por ejemplo Juan 2:3-7 o Salmo 23):", message);
        Assert.Equal(string.Empty, start.Passage);
        Assert.True(options);
    }

    [Fact]
    public void Adding_a_passage_with_several_verses_a_slide_and_a_second_version_makes_them_as_asked()
    {
        var asker = new Asker(new VersesRequest("Juan 3:16-19", 2, VerseLook.Bible, "NTV", "RVR"));
        var vm = New(TwoSlides(), asker);

        var change = vm.AddPassage(1);

        Assert.Equal(4, vm.SlideCount); // two slides of two verses
        var passage = Assert.Single(vm.Passages);
        Assert.Equal("Juan 3:16-19", passage.Reference);
        Assert.Equal(2, passage.PerSlide);
        Assert.Equal(VerseLook.Bible, passage.Look);
        Assert.Equal("RVR + NTV", passage.Versions);
        Assert.Equal(2, change!.Selected);
    }

    [Fact]
    public void Adding_a_passage_on_a_verse_slide_without_its_passage_fills_it()
    {
        var song = Sermon(Made(SermonFormat.Title, "La gracia"), Made(SermonFormat.Verse));
        var vm = New(song, new Asker(new VersesRequest("Juan 3:16-17")));

        var change = vm.AddPassage(1);

        Assert.Equal(3, vm.SlideCount); // the empty verse slide was taken out
        Assert.Equal(1, change!.Selected);
        Assert.Equal("RVR 3:16", vm.BuildSlide(1).MainText);
    }

    [Fact]
    public void A_passage_put_on_a_waiting_slide_keeps_what_was_put_on_it()
    {
        var waiting = Made(SermonFormat.Verse);
        var over = waiting.GetOverride()!;
        waiting.SetOverride(over with { Boxes = [.. over.TextBoxes, Note, Code], Elements = [Shape(1)], BackgroundMediaId = 7 });
        var vm = New(Sermon(Made(SermonFormat.Title, "La gracia"), waiting), new Asker(new VersesRequest("Juan 3:16-17")));

        vm.AddPassage(1);

        var first = vm.OverrideOf(1)!;
        Assert.Equal([Note, Code], first.TextBoxes.TakeLast(2));
        Assert.Equal((7, 1.0), (first.BackgroundMediaId!.Value, Assert.Single(first.FreeElements).X));
        Assert.DoesNotContain(vm.OverrideOf(2)!.TextBoxes, b => b.Qr);
    }

    [Fact]
    public void Adding_does_nothing_when_the_question_is_cancelled_or_the_passage_has_no_verses()
    {
        var vm = New(TwoSlides(), new Asker(null, new VersesRequest("Juan 3:99")));

        Assert.Null(vm.AddPassage(0));
        Assert.Null(vm.AddPassage(0)); // chapter 3 has only 36 verses: nothing to add
        Assert.Equal(2, vm.SlideCount);
    }

    [Fact]
    public void Without_a_Bible_nothing_is_asked_and_the_verse_is_written_by_hand()
    {
        var asker = new Asker(new VersesRequest("Juan 3:16"));
        var vm = New(TwoSlides(), asker, bible: false);

        Assert.False(vm.HasBible);
        Assert.Null(vm.AddPassage(0));
        Assert.Empty(asker.Asked);
        Assert.False(vm.ButtonsFor(null).Change);

        var (at, write) = vm.InsertSermonSlide(0, SermonFormat.Verse);
        Assert.Equal((1, false), (at, write));
        Assert.Equal("Versículo", vm.SlideLabel(1));
    }

    [Fact]
    public void An_editor_opened_without_the_main_window_has_no_Bible_either()
    {
        var vm = Plain(TwoSlides());

        Assert.False(vm.HasBible);
        Assert.Null(vm.AddPassage(0));
    }

    // ── La lista de versículos ───────────────────────────────────

    [Fact]
    public void The_list_says_each_passage_and_its_slides_and_keeps_the_line_chosen()
    {
        var vm = New(TwoSlides(), new Asker(new VersesRequest("Juan 3:16-17", 1, VerseLook.Sermon, null, "RVR")));
        var change = vm.AddPassage(0)!;

        var list = vm.ListVerses(change.Selected, null, change.PassageKey, change.PassageSlide);

        Assert.Equal(
            ["Juan 3:16-17  ·  RVR  ·  formato del sermón", "3:16  RVR 3:16", "3:17  RVR 3:17"],
            list.Rows.Select(r => r.Text));
        Assert.True(list.Rows[0].IsPassage);
        Assert.Equal(1, list.Chosen!.Slide);
        Assert.False(list.Chosen.IsPassage);

        // Asked again with the line chosen, it stays; a passage stays the passage.
        var again = vm.ListVerses(2, list.Rows[0]);
        Assert.True(again.Chosen!.IsPassage);
    }

    [Fact]
    public void A_sermon_without_verses_says_how_to_add_them_and_chooses_nothing()
    {
        var vm = New(TwoSlides(), new Asker());

        var list = vm.ListVerses(0, null);

        Assert.Equal("Este sermón todavía no tiene versículos de la Biblia. «➕ Agregar pasaje…» los suma.",
            Assert.Single(list.Rows).Text);
        Assert.Null(list.Chosen);
    }

    [Fact]
    public void A_verse_slide_still_without_its_passage_says_how_to_fill_it()
    {
        var vm = New(Sermon(Made(SermonFormat.Title, "La gracia"), Made(SermonFormat.Verse)), new Asker());

        Assert.True(vm.ShowsVersesTab(1));
        Assert.False(vm.ShowsVersesTab(0));
        var list = vm.ListVerses(1, null);

        Assert.StartsWith("Esta diapositiva de versículo todavía no tiene pasaje.", list.Rows[0].Text);
    }

    [Fact]
    public void The_buttons_follow_the_line_chosen_and_the_Bible()
    {
        var vm = New(TwoSlides(), new Asker(new VersesRequest("Juan 3:16-17")));
        var change = vm.AddPassage(0)!;
        var list = vm.ListVerses(change.Selected, null, change.PassageKey);

        Assert.Equal(new VerseButtons(false, false, false, false, false, false, null), vm.ButtonsFor(null));
        Assert.Equal(new VerseButtons(true, true, true, true, true, true, VerseLook.Sermon), vm.ButtonsFor(list.Rows[0]));

        var noBible = New(TwoSlides(), new Asker(), bible: false);
        Assert.False(noBible.ButtonsFor(null).Change);
    }

    // ── Sacar, editar y extender ─────────────────────────────────

    private static (SongDesignerViewModel Vm, ListChange Added, VerseList List) WithPassage(
        string passage = "Juan 3:16-18", params VersesRequest?[] more)
    {
        var asker = new Asker([new VersesRequest(passage), .. more]);
        var vm = New(TwoSlides(), asker);
        var change = vm.AddPassage(0)!;
        return (vm, change, vm.ListVerses(change.Selected, null, change.PassageKey));
    }

    [Fact]
    public void Taking_out_a_passage_removes_all_its_slides_and_choosing_one_removes_only_it()
    {
        var (vm, _, list) = WithPassage();

        var one = vm.RemoveVerses(2, list.Rows[2]);
        Assert.Equal(4, vm.SlideCount);
        Assert.Equal(2, one!.Selected);

        var all = vm.RemoveVerses(2, vm.ListVerses(2, null, one.PassageKey).Rows[0]);
        Assert.Equal(2, vm.SlideCount);
        Assert.Equal(1, all!.Selected); // the one before the last, as WPF's clamp
        Assert.Empty(vm.Passages);
    }

    [Fact]
    public void Taking_out_with_nothing_chosen_does_nothing()
    {
        var (vm, _, _) = WithPassage();

        Assert.Null(vm.RemoveVerses(1, null));
        Assert.Null(vm.RemoveVerses(1, new VerseRow("x", string.Empty, -1, false)));
        Assert.Equal(5, vm.SlideCount);
    }

    [Fact]
    public void Editing_the_passage_to_a_wider_range_adds_the_missing_verses_and_keeps_the_rest()
    {
        var (vm, _, list) = WithPassage("Juan 3:16-18", new VersesRequest("Juan 3:15-19"));
        var before = vm.BuildSlide(2);

        var change = vm.EditPassage(2, list.Rows[0]);

        Assert.NotNull(change);
        Assert.Equal(7, vm.SlideCount);
        Assert.Equal("Juan 3:15-19", Assert.Single(vm.Passages).Reference);
        Assert.Equal("RVR 3:15", vm.BuildSlide(1).MainText);
        Assert.Equal(before.MainText, vm.BuildSlide(3).MainText);
    }

    [Fact]
    public void Editing_asks_with_the_passage_it_has_and_an_example_two_verses_wider()
    {
        var asker = new Asker(new VersesRequest("Juan 3:16-18"), null);
        var vm = New(TwoSlides(), asker);
        var change = vm.AddPassage(0)!;
        var list = vm.ListVerses(change.Selected, null, change.PassageKey);

        Assert.Null(vm.EditPassage(1, list.Rows[0]));

        var (title, message, start, options) = asker.Asked[1];
        Assert.Equal("Editar el pasaje", title);
        Assert.Equal("Escribí el pasaje como lo querés. Hoy es Juan 3:16-18: por ejemplo «Juan 3:14-20» suma dos "
                     + "versículos antes y dos después. Lo que ya tiene queda como está.", message);
        Assert.Equal("Juan 3:16-18", start.Passage);
        Assert.Equal("RVR", start.Version);
        Assert.True(options);
    }

    [Fact]
    public void Editing_to_another_chapter_says_so_and_changes_nothing()
    {
        var (vm, _, list) = WithPassage("Juan 3:16-18", new VersesRequest("Juan 4:1-3"));
        using var notices = new ScriptedNotices();

        Assert.Null(vm.EditPassage(1, list.Rows[0]));

        var (message, title, _) = Assert.Single(notices.Asked);
        Assert.Equal("«Juan 4:1-3» es de otro capítulo. Para sumarlo usá «➕ Agregar pasaje…».", message);
        Assert.Equal("Editar el pasaje", title);
        Assert.Equal(5, vm.SlideCount);
    }

    [Fact]
    public void Editing_to_another_number_of_verses_a_slide_makes_the_slides_again_in_the_look_asked()
    {
        var (vm, _, list) = WithPassage("Juan 3:16-19", new VersesRequest("Juan 3:16-19", 2, VerseLook.Bible, null, "RVR"));

        vm.EditPassage(1, list.Rows[0]);

        Assert.Equal(4, vm.SlideCount); // two slides of two verses
        var passage = Assert.Single(vm.Passages);
        Assert.Equal(2, passage.PerSlide);
        Assert.Equal(VerseLook.Bible, passage.Look);
    }

    [Fact]
    public void One_more_before_and_after_brings_the_closest_verse_missing()
    {
        var (vm, added, list) = WithPassage("Juan 3:16-17");

        var after = vm.Widen(added.Selected, list.Rows[1], after: true);
        Assert.Equal(5, vm.SlideCount);
        Assert.Equal("Juan 3:16-18", Assert.Single(vm.Passages).Reference);
        Assert.Equal(added.PassageKey, after!.PassageKey);

        var before = vm.Widen(1, vm.ListVerses(1, null, added.PassageKey).Rows[1], after: false);
        Assert.NotNull(before);
        Assert.Equal("Juan 3:15-18", Assert.Single(vm.Passages).Reference);
        Assert.Equal("RVR 3:15", vm.BuildSlide(1).MainText);
    }

    [Fact]
    public void One_more_brings_back_a_verse_whose_slide_was_taken_out_before_going_outside()
    {
        var (vm, added, list) = WithPassage("Juan 3:16-18");
        vm.RemoveVerses(2, list.Rows[2]); // 3:17 out; the passage is 16-18 still

        var change = vm.Widen(1, vm.ListVerses(1, null, added.PassageKey).Rows[1], after: true);

        Assert.NotNull(change);
        Assert.Equal(5, vm.SlideCount);
        Assert.Equal("RVR 3:17", vm.BuildSlide(2).MainText);
    }

    [Fact]
    public void One_more_at_the_end_of_the_chapter_says_there_is_no_more_on_that_side()
    {
        var (vm, added, _) = WithPassage("Juan 3:34-36");
        using var notices = new ScriptedNotices();
        var row = vm.ListVerses(1, null, added.PassageKey).Rows[3];

        Assert.Null(vm.Widen(3, row, after: true));

        var (message, title, _) = Assert.Single(notices.Asked);
        Assert.Equal("Juan 3 no tiene más versículos de ese lado.", message);
        Assert.Equal("Extender el pasaje", title);
        Assert.Equal(5, vm.SlideCount);
    }

    // ── Formato del pasaje ───────────────────────────────────────

    [Fact]
    public void The_look_of_a_passage_changes_both_ways_keeping_the_words()
    {
        var (vm, _, list) = WithPassage("Juan 3:16-17");
        var words = vm.BuildSlide(1).MainText;

        Assert.True(vm.RelookPassage(list.Rows[0], VerseLook.Bible));
        Assert.Equal(VerseLook.Bible, Assert.Single(vm.Passages).Look);
        Assert.Equal(words, vm.BuildSlide(1).MainText);
        Assert.StartsWith("Juan 3:16", vm.BuildSlide(1).Caption); // the Bible's look keeps the reference as its caption

        Assert.False(vm.RelookPassage(list.Rows[0], VerseLook.Bible)); // already so
        Assert.True(vm.RelookPassage(list.Rows[0], VerseLook.Sermon));
        Assert.Equal(VerseLook.Sermon, Assert.Single(vm.Passages).Look);
    }

    private static SlideOverride Decorated(SlideOverride over) =>
        over with { BackgroundMediaId = 7, Elements = [new SlideElement(ElementKind.Circle, 10, 20, 300, 300)] };

    private static void AssertDecorated(SlideOverride? over)
    {
        Assert.Equal(7, over!.BackgroundMediaId);
        Assert.Equal(ElementKind.Circle, Assert.Single(over.FreeElements).Kind);
    }

    /// <summary>What was put on a passage's slide stays when the passage changes its look or is made again.</summary>
    [Fact]
    public void A_passage_keeps_its_pictures_and_its_background_in_every_change()
    {
        var verse = Made(SermonFormat.Verse);
        verse.SetOverride(Decorated(verse.GetOverride()!));
        var again = new Asker(new VersesRequest("Juan 3:16-17"), new VersesRequest("Juan 3:16-17", 2, VerseLook.Bible, null, "RVR"),
            new VersesRequest("Juan 3:16-17", 1, VerseLook.Bible, null, "RVR"));
        var vm = New(Sermon(verse), again);

        // On the empty verse slide: the first verse takes its place and what it had.
        vm.AddPassage(0);
        AssertDecorated(vm.OverrideOf(0));
        Assert.Null(vm.OverrideOf(1)!.BackgroundMediaId);

        var row = vm.ListVerses(0, null).Rows[0];
        Assert.True(vm.RelookPassage(row, VerseLook.Bible));
        AssertDecorated(vm.OverrideOf(0));
        Assert.True(vm.RelookPassage(row, VerseLook.Sermon));
        AssertDecorated(vm.OverrideOf(0));

        // Two verses a slide and the other look at once, and back to one.
        vm.EditPassage(0, row);
        Assert.Equal(1, vm.SlideCount);
        AssertDecorated(vm.OverrideOf(0));
        vm.EditPassage(0, vm.ListVerses(0, null).Rows[0]);
        Assert.Equal(2, vm.SlideCount);
        Assert.All(Enumerable.Range(0, 2), i => AssertDecorated(vm.OverrideOf(i)));
    }

    // ── La lista de diapositivas ─────────────────────────────────

    private static SongDesignerViewModel Three()
    {
        var song = Sermon(Made(SermonFormat.Title, "Uno"), Made(SermonFormat.TitleAndText), Made(SermonFormat.TitleAndPoints));
        song.Sections[0].Text = "Uno";
        song.Sections[1].Text = "Dos";
        song.Sections[2].Text = "Tres";
        return Plain(song);
    }

    private static string[] Words(SongDesignerViewModel vm) =>
        [.. Enumerable.Range(0, vm.SlideCount).Select(i => vm.BuildSlide(i).MainText)];

    [Fact]
    public void Duplicating_makes_a_copy_right_after_with_its_words_and_chooses_it()
    {
        var vm = Three();

        Assert.Equal(2, vm.DuplicateSlide(1));

        Assert.Equal(["Uno", "Dos", "Dos", "Tres"], Words(vm));
        Assert.Equal(vm.SlideLabel(1), vm.SlideLabel(2));
        Assert.Null(vm.DuplicateSlide(9));
    }

    [Fact]
    public void Duplicating_a_slide_keeps_what_was_changed_on_it_and_not_the_one_that_was_not()
    {
        var vm = Three();
        vm.SelectSlide(1);
        vm.ApplyStyle(1, new SongStyleForm("Arial", 70, true, false, "#FF0000", HAlign.Left, VAlign.Top));

        vm.DuplicateSlide(1);

        Assert.Equal("#FF0000", vm.OverrideOf(2)!.TextColor);
        Assert.Equal("Arial", vm.OverrideOf(2)!.FontFamily);
    }

    /// <summary>
    /// WPF keeps on «Guardar» only the empty slides that were already saved
    /// (a section with an Id): a copy of an empty slide is new, so it goes.
    /// </summary>
    [Fact]
    public void A_copy_of_an_empty_slide_is_not_kept_on_Guardar_as_in_WPF()
    {
        var song = Sermon(Made(SermonFormat.Title, "Uno"), Made(SermonFormat.Blank));
        song.Sections[0].Id = 1;
        song.Sections[0].Text = "Uno";
        song.Sections[1].Id = 2;
        song.Sections[1].Text = string.Empty;
        var vm = Plain(song);

        vm.DuplicateSlide(1);
        Assert.Equal(3, vm.SlideCount);
        vm.Save();

        Assert.Equal([1, 2], song.Sections.Select(s => s.Id));
    }

    [Fact]
    public void Deleting_chooses_the_next_slide_or_the_one_before_when_it_was_the_last()
    {
        var vm = Three();

        Assert.Equal(1, vm.DeleteSlide(1));
        Assert.Equal(["Uno", "Tres"], Words(vm));
        Assert.Equal(0, vm.DeleteSlide(1)); // the last one goes: the one before is chosen
        Assert.Equal(["Uno"], Words(vm));
        Assert.Equal(-1, vm.DeleteSlide(0));
        Assert.Equal(0, vm.SlideCount);
        Assert.Null(vm.DeleteSlide(0));
    }

    [Fact]
    public void Moving_a_slide_changes_its_place_with_its_words_and_its_edited_mark()
    {
        var vm = Three();
        vm.SelectSlide(0);
        vm.ApplyStyle(0, new SongStyleForm("Arial", 70, true, false, "#FF0000", HAlign.Left, VAlign.Top));

        Assert.True(vm.MoveSlide(0, 2));
        Assert.False(vm.MoveSlide(2, 2));
        Assert.False(vm.MoveSlide(0, 7));

        Assert.Equal(["Dos", "Tres", "Uno"], Words(vm));
        Assert.Equal("#FF0000", vm.OverrideOf(2)!.TextColor);
    }

    [Fact]
    public void The_edited_mark_goes_with_its_slide_when_another_is_deleted_or_moved()
    {
        var song = Sermon(Made(SermonFormat.Title, "Uno"), Made(SermonFormat.TitleAndText), Made(SermonFormat.TitleAndPoints));
        var vm = Plain(song);
        vm.SelectSlide(2);
        vm.ApplyStyle(2, new SongStyleForm("Arial", 70, true, false, "#00FF00", HAlign.Left, VAlign.Top));

        vm.DeleteSlide(0);
        vm.MoveSlide(1, 0);
        vm.Save();

        // Written to the slide that was edited (now the first), not to the one in its old place.
        Assert.Equal("#00FF00", song.Sections[0].GetOverride()!.TextColor);
        Assert.NotEqual("#00FF00", song.Sections[1].GetOverride()?.TextColor);
        Assert.Equal(["Puntos", "Texto"], song.Sections.Select(s => s.Label));
        Assert.Equal([0, 1], song.Sections.Select(s => s.Order));
    }

    [Fact]
    public void The_menu_of_the_list_is_WPFs_on_a_sermon_and_a_song()
    {
        SlideFormatClipboard.Copy("Versículo", null);
        var calls = new List<string>();
        var sermon = Three();

        var rows = sermon.SlideListMenu(1, () => calls.Add("dup"), () => calls.Add("del"), () => calls.Add("copy"),
            slides => calls.Add("paste " + string.Join(",", slides)));

        Assert.Equal(
            ["Duplicar", "Eliminar", string.Empty, "Copiar formato de «Texto»", "Pegar formato (es de «Versículo»)",
                "Pegar formato en todas las de «Versículo»"],
            rows.Select(r => r.Header));
        Assert.Equal("Supr", rows[1].Gesture);
        Assert.Null(rows[0].Gesture);
        Assert.False(rows[4].IsEnabled); // a verse's format does not fit a text slide
        Assert.True(rows[5].IsEnabled);

        rows[0].Click!();
        rows[1].Click!();
        rows[3].Click!();
        rows[5].Click!();
        Assert.Equal(["dup", "del", "copy", "paste "], calls);

        var song = Plain(new Song
        {
            Title = "Canción", Sections = [new SongSection { Label = "Verso 1", Text = "a" }],
        });
        Assert.Equal(["Duplicar", "Eliminar"], song.SlideListMenu(0, () => { }, () => { }, () => { }, _ => { })
            .Select(r => r.Header));
    }

    [Fact]
    public void Copying_the_format_of_a_slide_and_pasting_it_on_those_of_its_kind_keeps_the_words()
    {
        var song = Sermon(Made(SermonFormat.Title, "Uno"), Made(SermonFormat.Title, "Dos"), Made(SermonFormat.TitleAndPoints));
        song.Sections[0].Text = "Uno";
        song.Sections[1].Text = "Dos";
        var vm = Plain(song);
        vm.SelectSlide(0);
        vm.ApplyStyle(0, new SongStyleForm("Arial", 70, true, false, "#FF0000", HAlign.Left, VAlign.Top));

        vm.CopyFormat(0);
        Assert.Equal("Título", SlideFormatClipboard.KindName);
        Assert.Equal([0, 1], vm.SlidesForPaste());
        vm.PasteFormat(vm.SlidesForPaste());

        Assert.Equal("#FF0000", vm.OverrideOf(1)!.TextColor);
        Assert.Equal(["Uno", "Dos", Made(SermonFormat.TitleAndPoints).Text], Words(vm));
        vm.PasteFormat([2]); // another kind: skipped
        Assert.NotEqual("#FF0000", vm.OverrideOf(2)?.TextColor);
    }

    // ── Ida y vuelta con Windows ─────────────────────────────────

    [Fact]
    public void What_the_designer_saves_with_verses_is_read_the_same_by_the_library_as_Windows_reads_it()
    {
        using (var db = new AppDbContext(_path))
            db.Database.Migrate();
        var songs = new SongRepository(_path);
        var saved = songs.Save(TwoSlides());
        var song = songs.Get(saved.Id)!;

        var vm = New(song, new Asker(new VersesRequest("Juan 3:16-18", 1, VerseLook.Sermon, "NTV", "RVR")));
        var change = vm.AddPassage(0)!;
        vm.DuplicateSlide(change.Selected + 2);
        vm.MoveSlide(0, 1);
        vm.Save();
        songs.Save(song);

        // Read back as WPF's designer reads a sermon: the passages are those of the slides.
        var again = songs.Get(saved.Id)!;
        var overrides = again.Sections.Select(s => s.GetOverride()).ToList();
        var passages = SermonVerses.Passages(overrides);

        var passage = Assert.Single(passages);
        Assert.Equal("Juan 3:16-18", passage.Reference);
        Assert.Equal("RVR + NTV", passage.Versions);
        Assert.Equal(6, again.Sections.Count); // two slides, three verses and the duplicate
        Assert.Equal(again.Sections.Count, again.Sections.Select(s => s.Order).Distinct().Count());

        // Opened and saved again without a touch: nothing changes in what is stored.
        var stored = again.Sections.Select(s => (s.Label, s.Text, s.StyleJson)).ToList();
        var vm2 = New(again, new Asker());
        for (var i = 0; i < vm2.SlideCount; i++)
            vm2.SelectSlide(i);
        vm2.Save();
        songs.Save(again);
        Assert.Equal(stored, songs.Get(saved.Id)!.Sections.Select(s => (s.Label, s.Text, s.StyleJson)).ToList());
    }

    // ── Lo puesto a mano (revisión de la 28ab) ───────────────────

    private static readonly SlideTextBox Note = SlideTextBox.Fresh("Nota");
    private static readonly SlideTextBox Code = new("https://a.org", 0, 0, 300, 300, Qr: true, Fill: "#FFFFFF");

    private static SlideElement Shape(double x) => new(ElementKind.Circle, x, 20, 300, 300);

    /// <summary>A sermon with verses 16 to 19, one a slide, each with something of its own.</summary>
    private static (SongDesignerViewModel Vm, VerseList List) Dressed(VersesRequest? next = null, int boxesOn = 2)
    {
        var maker = New(TwoSlides(), new Asker(new VersesRequest("Juan 3:16-19")));
        maker.AddPassage(0);
        maker.Save();
        var song = Sermon([.. Enumerable.Range(0, maker.SlideCount).Select(i => new SongSection
        {
            Label = maker.SlideLabel(i), Text = maker.BuildSlide(i).MainText, Order = i,
        })]);
        for (var i = 0; i < song.Sections.Count; i++)
        {
            var over = maker.OverrideOf(i)!;
            if (i is >= 1 and <= 4)
                over = over with
                {
                    Elements = [Shape(i)],
                    Boxes = i == boxesOn ? [.. over.TextBoxes, Note, Code] : over.Boxes,
                    BackgroundMediaId = i == 4 ? 7 : null,
                };
            song.Sections[i].SetOverride(over);
        }

        var vm = New(song, new Asker(next));
        return (vm, vm.ListVerses(1, null, maker.OverrideOf(1)!.Verses!.Passage));
    }

    [Theory]
    [InlineData(VerseLook.Sermon)]
    [InlineData(VerseLook.Bible)]
    public void Making_a_passage_again_loses_nothing_put_on_any_of_its_slides(VerseLook look)
    {
        var (vm, list) = Dressed(new VersesRequest("Juan 3:16-19", 2, look, null, "RVR"));

        vm.EditPassage(1, list.Rows[0]);

        Assert.Equal(4, vm.SlideCount);
        Assert.Equal([1.0, 2], vm.OverrideOf(1)!.FreeElements.Select(e => e.X));
        Assert.Equal([3.0, 4], vm.OverrideOf(2)!.FreeElements.Select(e => e.X));
        Assert.Equal((null, 7), (vm.OverrideOf(1)!.BackgroundMediaId, vm.OverrideOf(2)!.BackgroundMediaId));
        Assert.Equal([Note, Code], vm.OverrideOf(1)!.TextBoxes.TakeLast(2));
        Assert.DoesNotContain(vm.OverrideOf(2)!.TextBoxes, b => b.Qr);
    }

    /// <summary>From 16-19 to 18-20 the slides of the 16 and the 17 go: it says what they had, and «Cancelar» leaves all as it was.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void A_verse_left_outside_does_not_take_what_was_put_on_it_without_asking(int perSlide)
    {
        var (vm, list) = Dressed(new VersesRequest("Juan 3:18-20", perSlide, VerseLook.Sermon, null, "RVR"), boxesOn: 1);
        using var notices = new ScriptedNotices().No().Yes();

        Assert.Null(vm.EditPassage(1, list.Rows[0]));
        Assert.Equal(6, vm.SlideCount);
        Assert.Contains(Code, vm.OverrideOf(1)!.TextBoxes);
        var (message, title, buttons) = Assert.Single(notices.Asked);
        Assert.Equal("Juan 3:16 queda afuera del pasaje nuevo, y su diapositiva tiene cosas que agregaste vos: "
                     + "un código QR, imágenes o figuras, cuadros de texto.\n\nSi seguís, se van con ella.", message.ReplaceLineEndings("\n"));
        Assert.Equal("Editar el pasaje", title);
        Assert.Equal(["Cancelar", "Cambiar igual"], buttons);

        Assert.NotNull(vm.EditPassage(1, list.Rows[0]));
        Assert.Equal("Juan 3:18-20", Assert.Single(vm.Passages).Reference);
    }

    /// <summary>
    /// Other verses of the chapter with as many a slide as before: what was
    /// put on the first slide (its boxes, its code, its pictures) stays on the first.
    /// </summary>
    [Theory]
    [InlineData(VerseLook.Sermon)]
    [InlineData(VerseLook.Bible)]
    public void Another_passage_of_the_chapter_with_as_many_a_slide_keeps_the_added_boxes(VerseLook look)
    {
        var (vm, list) = Dressed(new VersesRequest("Juan 3:30-33", 1, look, null, "RVR"), boxesOn: 1);

        vm.EditPassage(1, list.Rows[0]);

        Assert.Equal(6, vm.SlideCount);
        Assert.Equal(["RVR 3:30", "RVR 3:31", "RVR 3:32", "RVR 3:33"], Enumerable.Range(1, 4).Select(i => vm.BuildSlide(i).MainText));
        Assert.All(Enumerable.Range(1, 4), i => Assert.Equal(look, vm.OverrideOf(i)!.Verses!.Look));
        Assert.Equal([Note, Code], vm.OverrideOf(1)!.TextBoxes.TakeLast(2));
        Assert.Equal(1, vm.OverrideOf(1)!.FreeElements[0].X);
        Assert.DoesNotContain(vm.OverrideOf(2)!.TextBoxes, b => b.Qr);
    }

    /// <summary>A code on the third slide stays on the third, or on the last when the new passage is shorter.</summary>
    [Theory]
    [InlineData("Juan 3:30-33", 4, 3)]
    [InlineData("Juan 3:30-31", 2, 2)]
    [InlineData("Juan 3:30", 1, 1)]
    public void Another_passage_of_the_chapter_keeps_what_was_put_on_any_slide(string passage, int slides, int codeOn)
    {
        var (vm, list) = Dressed(new VersesRequest(passage, 1, VerseLook.Sermon, null, "RVR"), boxesOn: 3);

        vm.EditPassage(1, list.Rows[0]);

        Assert.Equal(2 + slides, vm.SlideCount);
        Assert.Equal([codeOn], Enumerable.Range(1, slides).Where(i => vm.OverrideOf(i)!.TextBoxes.Any(b => b.Qr)));
        Assert.Contains(Note, vm.OverrideOf(codeOn)!.TextBoxes);
        // The shapes of the four and the background of the fourth are all there.
        Assert.Equal([1d, 2, 3, 4], Enumerable.Range(1, slides).SelectMany(i => vm.OverrideOf(i)!.FreeElements).Select(e => e.X).Order());
        Assert.Equal(7, vm.OverrideOf(slides)!.BackgroundMediaId);
    }

    /// <summary>With one of its verses still there it is the same passage: that slide is not touched.</summary>
    [Fact]
    public void A_passage_that_keeps_one_of_its_verses_is_not_made_again()
    {
        var (vm, list) = Dressed(new VersesRequest("Juan 3:19-21", 1, VerseLook.Sermon, null, "RVR"), boxesOn: 4);
        using var notices = new ScriptedNotices().Yes(); // the pictures of the 16, 17 and 18 go
        var kept = vm.OverrideOf(4);

        vm.EditPassage(1, list.Rows[0]);

        Assert.Equal(["RVR 3:19", "RVR 3:20", "RVR 3:21"], Enumerable.Range(1, 3).Select(i => vm.BuildSlide(i).MainText));
        Assert.Equal(Json(kept), Json(vm.OverrideOf(1)));
    }

    [Fact]
    public void The_boxes_put_by_hand_survive_both_looks_and_reset()
    {
        var (vm, list) = Dressed();
        var before = Json(vm.OverrideOf(2));

        vm.RelookPassage(list.Rows[0], VerseLook.Bible);
        Assert.Equal([Note, Code], vm.OverrideOf(2)!.TextBoxes);
        vm.SelectSlide(2);
        Assert.Equal([Note, Code], vm.ResetSlide(2).TextBoxes);
        vm.RelookPassage(vm.ListVerses(1, null, list.Rows[0].Key).Rows[0], VerseLook.Sermon);

        // The reference is the verse's again, not the first box.
        Assert.Equal(before, Json(vm.OverrideOf(2)));
    }

    [Fact]
    public void Pasting_a_format_never_turns_a_box_into_a_code_nor_loses_one()
    {
        var one = Made(SermonFormat.Title, "Uno");
        var two = Made(SermonFormat.Title, "Dos");
        one.SetOverride(one.GetOverride()! with { Boxes = [Code] });
        two.SetOverride(two.GetOverride()! with { Boxes = [Note] });
        var vm = Plain(Sermon(one, two));

        vm.ApplyToAll(0);
        Assert.Equal([Note], vm.OverrideOf(1)!.TextBoxes);
        vm.CopyFormat(1);
        vm.PasteFormat([0]);
        Assert.Equal([Code], vm.OverrideOf(0)!.TextBoxes);
    }
}
