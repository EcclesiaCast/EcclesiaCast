using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

public sealed class SongEditorViewModelTests
{
    private static readonly IReadOnlyList<SlideTheme> Themes =
        [new SlideTheme { Id = 1, Name = "Azul" }, new SlideTheme { Id = 2, Name = "Negro" }];

    private static Song Existing(int? theme = null) => new()
    {
        Id = 7,
        Title = "Una",
        Artist = "Alguien",
        ThemeId = theme,
        Sections =
        [
            new SongSection { Label = "Verso", Text = "uno", StyleJson = "{\"a\":1}" },
            new SongSection { Label = "Verso", Text = "dos" },
        ],
    };

    [Fact]
    public void A_new_song_starts_empty_with_the_main_theme()
    {
        var editor = new SongEditorViewModel(null, Themes);

        Assert.Equal("Nueva canción", editor.WindowTitle);
        Assert.Equal(string.Empty, editor.InitialLyrics);
        Assert.Equal(["(Tema principal)", "Azul", "Negro"], editor.Themes.Select(t => t.Label));
        Assert.Null(editor.SelectedTheme!.Id);
    }

    [Fact]
    public void A_shared_theme_of_the_song_comes_chosen()
    {
        var editor = new SongEditorViewModel(Existing(theme: 2), Themes);

        Assert.Equal("Editar canción", editor.WindowTitle);
        Assert.Equal("Negro", editor.SelectedTheme!.Label);
        Assert.Equal(3, editor.Themes.Count);
    }

    [Fact]
    public void A_theme_of_its_own_is_offered_apart_and_survives_saving()
    {
        var editor = new SongEditorViewModel(Existing(theme: 40), Themes);

        Assert.Equal("(Tema propio de esta canción)", editor.Themes[1].Label);
        Assert.Equal(40, editor.SelectedTheme!.Id);
        Assert.Null(editor.TrySave("Una", "", "", "uno"));
        Assert.Equal(40, editor.Result!.ThemeId);
    }

    [Theory]
    [InlineData("  ", "letra", SongEditorField.Title, "La canción necesita un título.")]
    [InlineData("Título", " \n \n", SongEditorField.Lyrics, "La letra está vacía.")]
    public void What_is_missing_is_said_and_pointed_at(string title, string lyrics, SongEditorField field, string error)
    {
        var editor = new SongEditorViewModel(null, Themes);

        Assert.Equal(field, editor.TrySave(title, "", "", lyrics));
        Assert.Equal(error, editor.Error);
        Assert.Null(editor.Result);
    }

    [Fact]
    public void The_song_is_made_trimmed_and_a_text_written_again_keeps_the_design_of_its_place()
    {
        var editor = new SongEditorViewModel(Existing(), Themes);
        editor.SelectedTheme = editor.Themes[1];

        Assert.Null(editor.TrySave("  Otra  ", " Autor ", "   ", "tres\n\ncuatro\n\ncinco"));

        var song = editor.Result!;
        Assert.Equal(7, song.Id);
        Assert.Equal("Otra", song.Title);
        Assert.Equal("Autor", song.Artist);
        Assert.Null(song.Copyright);
        Assert.Equal(1, song.ThemeId);
        Assert.Equal(["{\"a\":1}", null, null], song.Sections.Select(s => s.StyleJson));
    }

    /// <summary>«A:1» is a slide with those words and that design; «:9», one with only a picture.</summary>
    private static Song Designed(params string[] slides) => new()
    {
        Id = 7,
        Title = "Una",
        Sections = [.. slides.Select((s, i) => new SongSection
        {
            Order = i, Label = "Verso", Text = s.Split(':')[0],
            StyleJson = $"{{\"BackgroundMediaId\":{s.Split(':')[1]}}}",
        })],
    };

    [Theory]
    [InlineData("A:1 B:2 C:3", "A|B|C", "A:1 B:2 C:3")]
    [InlineData("A:1 :9 B:2", "A|B", "A:1 :9 B:2")] // a picture alone stays, and takes nobody's place
    [InlineData(":9 A:1 :8", "A2", ":9 A2:1 :8")]
    [InlineData("A:1 :9 B:2", "B", ":9 B:2")]
    [InlineData("A:1 B:2 C:3", "A1|A2|B|C", "A1:1 A2: B:2 C:3")] // split
    [InlineData("A:1 B:2 C:3", "N|A|B|C", "N: A:1 B:2 C:3")]
    [InlineData("A:1 B:2 C:3", "A|C|D", "A:1 C:3 D:")]
    [InlineData("A:1 B:2 C:3", "C|A|B", "C:3 A:1 B:2")]
    [InlineData("A:1 B:2 C:3", "A|X|C", "A:1 X:2 C:3")]
    [InlineData("A:1 B:2", "X|Y", "X:1 Y:2")]
    [InlineData("A:1 B:2 A:3", "A|B|X|A", "A:1 B:2 X: A:3")]
    public void Each_design_stays_with_its_words(string before, string lyrics, string after)
    {
        var editor = new SongEditorViewModel(Designed(before.Split(' ')), Themes);

        Assert.Null(editor.TrySave("Una", "", "", lyrics.Replace("|", "\n\n")));

        var sections = editor.Result!.Sections;
        Assert.Equal(after, string.Join(' ', sections.Select(s => $"{s.Text}:{s.GetOverride()?.BackgroundMediaId}")));
        Assert.Equal(Enumerable.Range(0, sections.Count), sections.Select(s => s.Order));
    }

    /// <summary>A paragraph corrected while another is added before it: the designs do not cross.</summary>
    [Fact]
    public void A_design_follows_its_corrected_words_past_a_new_paragraph()
    {
        var editor = new SongEditorViewModel(Designed("Cristo vive hoy en mi:1", "Santo santo es el Señor:2"), Themes);

        editor.TrySave("Una", "", "", "Un comienzo nuevo\n\nCristo vive hoy en mí\n\nSanto santo es Dios el Señor");

        Assert.Equal([null, 1, 2], editor.Result!.Sections.Select(s => s.GetOverride()?.BackgroundMediaId));
    }

    [Fact]
    public void The_label_of_a_picture_alone_does_not_name_the_paragraphs_after_it()
    {
        var song = Designed("A:1", ":9", "B:2");
        song.Sections[0].Label = "1";
        song.Sections[1].Label = "Nueva";
        song.Sections[2].Label = "2";

        var editor = new SongEditorViewModel(song, Themes);
        editor.TrySave("Una", "", "", editor.InitialLyrics);

        Assert.Equal(["1", "Nueva", "2"], editor.Result!.Sections.Select(s => s.Label));
    }

    /// <summary>A song that is only pictures has no lyrics to ask for; one that had them cannot lose them all.</summary>
    [Fact]
    public void A_song_of_only_pictures_is_saved_and_one_left_without_its_words_is_not()
    {
        var pictures = new SongEditorViewModel(Designed(":8", ":9"), Themes);
        Assert.Null(pictures.TrySave("Otro título", "", "", pictures.InitialLyrics));
        Assert.Equal([8, 9], pictures.Result!.Sections.Select(s => s.GetOverride()!.BackgroundMediaId!.Value));

        var words = new SongEditorViewModel(Designed("A:1", ":9"), Themes);
        Assert.Equal(SongEditorField.Lyrics, words.TrySave("Una", "", "", " "));
    }
}
