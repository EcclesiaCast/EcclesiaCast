using System.Text.RegularExpressions;
using EcclesiaCast.Core.Ui;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// The welcome tour and the tutorials on the Mac: no key, program or folder
/// the Mac does not have (batch 22a, point 6), and on Windows not one letter
/// different.
/// </summary>
public class TourMacTextsTests
{
    private static readonly Feature[] NotOnTheMac =
        [Feature.YouTubeBrowser, Feature.WebPanel, Feature.WindowCapture];

    // What a Mac reader should never meet: the Windows names of keys and things.
    private static readonly Regex WindowsWords = new(
        @"Ctrl|Supr|Explorador|Windows|PowerPoint|\bF[1-4]\b|\bF3\b", RegexOptions.CultureInvariant);

    private static IEnumerable<(string Where, TourStep Step)> StepsOnTheMac()
    {
        var mac = new MacLike(NotOnTheMac);
        foreach (var step in TourParts.StepsHere(WelcomeTour.Steps, mac))
            yield return ("recorrido", step);
        foreach (var tutorial in TutorialFile.LoadBuiltIn())
            foreach (var step in TourParts.StepsHere(tutorial.Steps, mac))
                yield return (tutorial.Id, step);
    }

    [Fact]
    public void On_the_Mac_no_step_names_a_key_or_a_program_it_does_not_have()
    {
        var found = StepsOnTheMac()
            // Bringing songs from PowerPoint files is on the Mac too: there the word is right.
            .Where(s => s.Step.Highlight != "PowerPointFiles")
            .Where(s => WindowsWords.IsMatch(s.Step.Title) || WindowsWords.IsMatch(s.Step.Text))
            .Select(s => $"{s.Where}: «{s.Step.Title}» → {s.Step.Text}")
            .ToList();

        Assert.Empty(found);
    }

    [Fact]
    public void On_Windows_the_steps_are_exactly_the_ones_in_the_files()
    {
        var windows = new AllFeatures();
        Assert.Equal(WelcomeTour.Steps, TourParts.StepsHere(WelcomeTour.Steps, windows));
        foreach (var tutorial in TutorialFile.LoadBuiltIn())
            Assert.Equal(tutorial.Steps, TourParts.StepsHere(tutorial.Steps, windows));
    }

    [Fact]
    public void On_Windows_the_texts_still_name_the_keys_of_Windows()
    {
        // The Mac texts are extra: what Windows says did not move.
        var all = TutorialFile.LoadBuiltIn().SelectMany(t => t.Steps).Concat(WelcomeTour.Steps).ToList();
        Assert.Contains(all, s => s.Text.Contains("Ctrl+clic", StringComparison.Ordinal));
        Assert.Contains(all, s => s.Text.Contains("Explorador", StringComparison.Ordinal));
        Assert.Contains(all, s => s.Text.Contains("(F4)", StringComparison.Ordinal));
        Assert.DoesNotContain(all, s => s.Text.Contains('⌘') && s.MacText is null);
    }

    [Fact]
    public void The_Mac_text_of_a_step_is_what_the_Mac_reads()
    {
        var step = new TourStep("x", "Título", "Ctrl+clic", MacTitle: "Título Mac", MacText: "⌘+clic");

        var mac = TourParts.ForSystem([step], PlatformSystem.Mac).Single();
        Assert.Equal("Título Mac", mac.Title);
        Assert.Equal("⌘+clic", mac.Text);
        Assert.Same(step, TourParts.ForSystem([step], PlatformSystem.Windows).Single());
    }

    [Fact]
    public void A_step_with_only_a_Mac_text_keeps_its_title()
    {
        var step = new TourStep("x", "Título", "uno", MacText: "dos");

        var mac = TourParts.ForSystem([step], PlatformSystem.Mac).Single();
        Assert.Equal("Título", mac.Title);
        Assert.Equal("dos", mac.Text);
    }

    [Fact]
    public void The_Mac_card_of_a_tutorial_has_its_own_title_when_it_has_one()
    {
        var all = TutorialFile.LoadBuiltIn();
        var more = all.Single(t => t.Id.StartsWith("09", StringComparison.Ordinal));

        Assert.Equal(more.Title, TourParts.CardOf(more, PlatformSystem.Windows).Title);
        Assert.Equal("YouTube, fondos gratis y un fondo al azar", TourParts.CardOf(more, PlatformSystem.Mac).Title);

        var songs = all.Single(t => t.Id.StartsWith("01", StringComparison.Ordinal));
        Assert.Equal(songs.Title, TourParts.CardOf(songs, PlatformSystem.Mac).Title);
        Assert.Equal(songs.Summary, TourParts.CardOf(songs, PlatformSystem.Mac).Summary);
    }

    [Fact]
    public void The_file_reads_the_Mac_lines()
    {
        const string file = """
            titulo: Uno
            titulo-mac: Uno en Mac
            resumen: Resumen
            resumen-mac: Resumen en Mac

            [paso]
            titulo: A
            texto: Con Ctrl.
            texto-mac: Con ⌘.

            [paso]
            titulo: B
            texto: Dos

            [paso]
            titulo: C
            texto: Tres
            """;

        Assert.True(TutorialFile.TryParse("x", file, out var tutorial, out var error), error);
        Assert.Equal("Uno en Mac", tutorial!.MacTitle);
        Assert.Equal("Resumen en Mac", tutorial.MacSummary);
        Assert.Equal("Con ⌘.", tutorial.Steps[0].MacText);
        Assert.Null(tutorial.Steps[1].MacText);
        Assert.Equal("Con Ctrl.", tutorial.Steps[0].Text);
    }

    [Fact]
    public void A_Mac_text_too_long_for_the_card_is_not_accepted()
    {
        var file = "titulo: Uno\n[paso]\ntitulo: A\ntexto: a\ntexto-mac: " + new string('x', WelcomeTour.MaxTextLength + 1)
            + "\n[paso]\ntitulo: B\ntexto: b\n[paso]\ntitulo: C\ntexto: c\n";

        Assert.False(TutorialFile.TryParse("x", file, out _, out var error));
        Assert.Contains("texto-mac", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_Mac_text_of_the_files_fits_in_a_card()
    {
        foreach (var (where, step) in StepsOnTheMac())
            Assert.True(step.Text.Length <= WelcomeTour.MaxTextLength, $"{where}: «{step.Title}» tiene {step.Text.Length} letras.");
    }
}
