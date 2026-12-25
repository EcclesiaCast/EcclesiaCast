using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Themes;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// «Pegar formato» between a passage in the Bible's look and one in the
/// sermon's, and between words and a code: from the grid and from the editor
/// it comes out the same, with nothing lost and the reference once.
/// </summary>
[Collection("ViewModels")]
public sealed class PasteSlideFormatTests
{
    private static readonly SlideTextBox Code = new("https://a.example", 0, 0, 300, 300, Qr: true, Fill: "#FFFFFF");

    private static SlideTextBox Box(string text) => new(text, 100, 100, 600, 200);

    private static SlideOverride Verse(VerseLook look, params SlideTextBox[] boxes) =>
        new(Verses: new SlideVerses("p1", 43, "Juan", 3, 16, 16) { Look = look }, Boxes: boxes);

    public static TheoryData<string, string> Cases => new()
    {
        { "bible>sermon", "Nota|https://a.example" },
        { "sermon>bible", "Juan 3:16|Nota" },
        { "code>words", "Nota" },
        { "words>code", "https://a.example" },
    };

    private static (SlideOverride Source, SlideOverride Target) Of(string name) => name switch
    {
        "bible>sermon" => (Verse(VerseLook.Bible, Box("Otra")), Verse(VerseLook.Sermon, Box("Juan 3:16"), Box("Nota"), Code)),
        "sermon>bible" => (Verse(VerseLook.Sermon, Box("Juan 1:1"), Box("Otra")), Verse(VerseLook.Bible, Box("Nota"))),
        "code>words" => (new(Boxes: [Code]), new(Boxes: [Box("Nota")])),
        _ => (new(Boxes: [Box("Nota")]), new(Boxes: [Code])),
    };

    private static Song Sermon(SlideOverride source, SlideOverride target)
    {
        var song = new Song { Title = "Prédica", IsSermon = true };
        foreach (var over in new[] { source, target })
        {
            var section = new SongSection { Label = "Versículo", Text = "Porque de tal manera", Order = song.Sections.Count };
            section.SetOverride(over);
            song.Sections.Add(section);
        }

        return song;
    }

    private static void Check(string expected, SlideOverride target, SlideOverride? pasted)
    {
        Assert.Equal(expected, string.Join('|', pasted!.TextBoxes.Select(b => b.Text)));
        Assert.All(pasted.TextBoxes, b => Assert.Equal(b.Text.StartsWith("https"), b.Qr));
        if (target.Verses is not null)
            Assert.NotEqual(target.Verses.Look, pasted.Verses!.Look);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void From_the_grid(string name, string expected)
    {
        var (source, target) = Of(name);
        using var world = new ViewModelWorld();
        var id = world.Songs.Save(Sermon(source, target)).Id;
        var vm = world.Build();
        vm.SelectedSong = world.Songs.Get(id);

        vm.CopySlideFormatCommand.Execute(vm.Slides[0]);
        vm.PasteSlideFormatCommand.Execute(vm.Slides[1]);

        Check(expected, target, world.Songs.Get(id)!.Sections.OrderBy(s => s.Order).Last().GetOverride());
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void From_the_editor(string name, string expected)
    {
        var (source, target) = Of(name);
        var vm = new SongDesignerViewModel(Sermon(source, target), new SlideTheme(), new FixedColorPicker(null), new NoFonts());

        vm.CopyFormat(0);
        vm.PasteFormat([1]);

        Check(expected, target, vm.OverrideOf(1));
    }
}
