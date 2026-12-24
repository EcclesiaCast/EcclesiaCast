using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// Review of tanda 28n: Windows and the Mac open the same library. A sermon
/// designed on one (every format, a design with every field away from its
/// default) is read, shown and saved again by the other without losing
/// anything, through a real database; and what the Mac's editor writes is
/// only what Windows reads.
/// </summary>
public sealed class SermonLibraryRoundTripTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"ecclesiacast-test-{Guid.NewGuid():N}.db");

    public SermonLibraryRoundTripTests()
    {
        using var db = new AppDbContext(_path);
        db.Database.Migrate();
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        foreach (var file in new[] { _path, _path + "-wal", _path + "-shm" })
        {
            try { File.Delete(file); } catch (IOException) { }
        }
    }

    /// <summary>A design with every field set, and none at the value it would take by itself.</summary>
    private static SermonDesign Full(bool transparent = false) =>
        new("Mío de Windows", "Hecho en Windows", "Georgia", "#F0E6D2", "#1A2B3C", "#E8B931", SermonLayout.Right, Bold: false)
        {
            Background2 = "#0C1018",
            Angle = 45,
            Transparent = transparent,
            TitleFont = "Trebuchet MS",
            TitleStyle = new SermonPart(150, 280, 1500, 420, 120, "#FFFFFF", "Georgia", HAlign.Right, VAlign.Top,
                Bold: true, Italic: true, TextCase.Upper, "#B3112233", "#E8B931", BarPlace.Left),
            HeadingStyle = new SermonPart(160, 60, 1480, 170, 84, "#E8B931", "Trebuchet MS", HAlign.Center, VAlign.Bottom,
                Bold: true, Italic: false, TextCase.Upper, "#40000000", "#FFFFFF", BarPlace.Under),
            BodyStyle = new SermonPart(170, 300, 1460, 640, 60, "#F0E6D2", "Verdana", HAlign.Left, VAlign.Top,
                Bold: false, Italic: true, TextCase.None, "#26000000", null, BarPlace.None),
            VerseStyle = new SermonPart(200, 140, 1400, 620, 74, "#FFFFFF", "Georgia", HAlign.Center, VAlign.Center,
                Bold: true, Italic: true, TextCase.None, null, "#E8B931", BarPlace.Left),
            ReferenceStyle = new SermonPart(220, 820, 1360, 120, 48, "#E8B931", "Trebuchet MS", HAlign.Left, VAlign.Bottom,
                Bold: false, Italic: false, TextCase.Upper, "#B3445566", "#FFFFFF", BarPlace.Under),
        };

    /// <summary>A sermon with one slide of every format, wearing the design, saved as Windows saves it.</summary>
    private (Song Song, SlideTheme Theme) SaveSermon(SermonDesign design)
    {
        var songs = new SongRepository(_path);
        var themes = new ThemeRepository(_path);
        var theme = design.ApplyTo(new SlideTheme { Name = "Sermón" });

        var sections = SermonSlides.Formats
            .Select(f => SermonSlides.Create(f.Format, theme.TextColor, "La gracia que alcanza", design))
            .ToList();
        // The verse as the Bible brings it in Windows: its passage and a second version.
        var verse = sections[SermonSlides.Formats.ToList().FindIndex(f => f.Format == SermonFormat.Verse)];
        verse.Text = "Porque de tal manera amó Dios al mundo";
        verse.SetOverride(verse.GetOverride()! with
        {
            Verses = new SlideVerses("p1", 43, "Juan", 3, 16, 16, Version: "RVR", SecondVersion: "NTV",
                SecondText: "Pues Dios amó tanto al mundo", SecondInBox: true),
        });
        sections.First(s => s.Text.Length == 0 && s.Label != verse.Label).Text = "• Primer punto\n• Segundo punto";

        var song = songs.Save(new Song { Title = "La gracia que alcanza", IsSermon = true, Sections = sections });
        theme.OwnerSongId = song.Id;
        theme = themes.Save(theme);
        song.ThemeId = theme.Id;
        song = songs.Save(song);
        return (songs.Get(song.Id)!, themes.Get(theme.Id)!);
    }

    private static List<(string? Label, string Text, string? Style)> Stored(Song song) =>
        [.. song.Sections.Select(s => (s.Label, s.Text, s.StyleJson))];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_design_with_every_field_comes_back_from_the_library_as_it_was_saved(bool transparent)
    {
        var design = Full(transparent);

        var (_, theme) = SaveSermon(design);

        Assert.Equal(design, SermonDesign.Of(theme));
        Assert.Equal(design.ToJson(), theme.DesignJson);
    }

    [Fact]
    public void The_Macs_designer_saves_every_format_again_without_changing_a_letter()
    {
        var (song, theme) = SaveSermon(Full());
        var before = Stored(song);

        // Opened on the Mac, every slide looked at, saved.
        var vm = new SongDesignerViewModel(song, theme, new FixedColorPicker(null), new NoFonts());
        for (var i = 0; i < vm.SlideCount; i++)
        {
            vm.SelectSlide(i);
            Assert.NotNull(vm.BuildSlide(i));
        }

        vm.Save();
        Assert.True(vm.Saved);
        var songs = new SongRepository(_path);
        songs.Save(song);

        Assert.Equal(before, Stored(songs.Get(song.Id)!));
        Assert.Equal(Full(), SermonDesign.Of(new ThemeRepository(_path).Get(theme.Id)!));
    }

    [Fact]
    public void Applying_a_format_to_its_kind_and_resetting_a_slide_keep_the_words_and_write_only_what_Windows_reads()
    {
        var (song, theme) = SaveSermon(Full());
        var words = song.Sections.Select(s => s.Text).ToList();
        var vm = new SongDesignerViewModel(song, theme, new FixedColorPicker(null), new NoFonts());

        for (var i = 0; i < vm.SlideCount; i++)
        {
            vm.SelectSlide(i);
            vm.ApplyToAll(i);
            vm.ResetSlide(i);
        }

        vm.Save();
        var songs = new SongRepository(_path);
        songs.Save(song);
        var read = songs.Get(song.Id)!;

        Assert.Equal(words, read.Sections.Select(s => s.Text));
        foreach (var section in read.Sections)
        {
            // What was written reads back whole, as the same design.
            var over = section.GetOverride();
            Assert.Equal(section.StyleJson, over is null ? null : System.Text.Json.JsonSerializer.Serialize(over));
            foreach (var color in ColorsOf(over))
                Assert.True(SermonDesignEditor.ReadOnBoth(color), $"«{color}» no lo lee Windows");
        }
    }

    [Fact]
    public void The_Macs_design_editor_gives_back_the_same_design_when_nothing_was_changed()
    {
        var (song, theme) = SaveSermon(Full());
        var design = SermonDesign.Of(theme)!;
        var editor = new SermonDesignEditor(new SermonDesignRequest
        {
            Title = "Diseño", Song = song, Design = design, Theme = theme, Slides = [],
        }, AnyColor);

        // Every field of every block goes through the editor as the window loads and reads it back.
        var background = editor.Background();
        editor.SetBackground(background.Transparent, background.Background, background.Gradient, background.Background2,
            background.Way);
        for (var kind = 0; kind < SermonDesignEditor.Kinds.Count; kind++)
        {
            editor.ChooseKind(kind);
            for (var part = 0; part < SermonDesignEditor.Kinds[kind].Parts.Count; part++)
            {
                editor.ChoosePart(part);
                var form = editor.LoadPart();
                editor.SetPart(new SermonPartChange(form.Font, form.Size, form.Bold, form.Italic, form.Upper, form.Color,
                    form.Align, form.Filled, form.BarPlace));
                editor.Place(form.Top, form.Width, form.Height, widthMoved: false);
            }
        }

        Assert.Equal(design, editor.Design);
        Assert.Same(design, editor.OnlyHere().Design);
        Assert.Equal(song.ThemeId, theme.Id);
    }

    [Theory]
    [InlineData("rgb(255,0,0)")]
    [InlineData("hsl(0,100%,50%)")]
    [InlineData("hsv(0,100%,100%)")]
    public void The_Macs_design_editor_does_not_take_a_colour_Windows_cannot_read(string written)
    {
        var editor = new SermonDesignEditor(new SermonDesignRequest
        {
            Title = "Diseño", Song = new Song(), Design = Full(), Theme = new SlideTheme(), Slides = [],
        }, AnyColor);
        var form = editor.LoadPart();

        editor.SetPart(new SermonPartChange(form.Font, form.Size, form.Bold, form.Italic, form.Upper, written,
            form.Align, form.Filled, form.BarPlace));
        editor.SetBackground(false, written, true, written, GradientWay.Down);

        Assert.Equal(Full().TitleStyle!.Color, editor.Design.TitleStyle!.Color);
        Assert.Equal(Full().Background, editor.Design.Background);
        Assert.Null(editor.Design.Background2);
        Assert.False(editor.IsColor(written));
    }

    [Theory]
    [InlineData("#FF0000", true)]
    [InlineData("#80FF0000", true)]
    [InlineData("#F00", true)]
    [InlineData("Red", true)]
    [InlineData(" White ", true)]
    [InlineData("rgb(1,2,3)", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Both_systems_read_a_hex_or_a_name(string? text, bool read) =>
        Assert.Equal(read, SermonDesignEditor.ReadOnBoth(text));

    /// <summary>A screen that reads anything (Avalonia reads «rgb(…)» too).</summary>
    private static (byte R, byte G, byte B)? AnyColor(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : ((byte)1, (byte)2, (byte)3);

    private static IEnumerable<string> ColorsOf(SlideOverride? over)
    {
        if (over is null)
            yield break;
        foreach (var color in new[] { over.TextColor, over.OutlineColor })
        {
            if (color is not null)
                yield return color;
        }

        foreach (var box in over.TextBoxes)
        {
            foreach (var color in new[] { box.Color, box.Fill, box.Bar })
            {
                if (color is not null)
                    yield return color;
            }
        }
    }
}
