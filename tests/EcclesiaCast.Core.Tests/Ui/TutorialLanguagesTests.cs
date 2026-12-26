using EcclesiaCast.Core.Bible;
using EcclesiaCast.Core.Ui;

namespace EcclesiaCast.Core.Tests.Ui;

/// <summary>The tutorials in the other languages light and open the same things as in Spanish.</summary>
public class TutorialLanguagesTests
{
    [Theory]
    [InlineData("pt-BR")]
    [InlineData("en")]
    [InlineData("it")]
    public void Every_tutorial_is_translated_with_the_same_steps_and_targets(string language)
    {
        var spanish = TutorialFile.LoadBuiltIn();
        var assembly = typeof(TutorialFile).Assembly;
        foreach (var original in spanish)
        {
            using var stream = assembly.GetManifestResourceStream($"Tutorials/{language}/{original.Id}.txt");
            Assert.True(stream is not null, original.Id);
            using var reader = new StreamReader(stream!);
            Assert.True(TutorialFile.TryParse(original.Id, reader.ReadToEnd(), out var translated, out var error), $"{original.Id}: {error}");

            Assert.Equal(
                original.Steps.Select(s => (s.Target, s.Open, s.Highlight, s.Picture, Mac: s.MacText is not null, MacTitle: s.MacTitle is not null)),
                translated!.Steps.Select(s => (s.Target, s.Open, s.Highlight, s.Picture, Mac: s.MacText is not null, MacTitle: s.MacTitle is not null)));
            Assert.Equal(original.MacTitle is null, translated.MacTitle is null);
            Assert.Equal(original.MacSummary is null, translated.MacSummary is null);
            Assert.All(original.Steps.Zip(translated.Steps), pair => Assert.NotEqual(pair.First.Text, pair.Second.Text));
        }

        Assert.Equal(spanish.Select(t => t.Id), TutorialFile.LoadBuiltIn(language).Select(t => t.Id));
    }

    [Fact]
    public void A_step_the_translation_lacks_stays_in_Spanish()
    {
        var spanish = TutorialFile.LoadBuiltIn()[0];
        var other = TutorialFile.LoadBuiltIn("en")[0];
        var shorter = other with { Steps = [.. other.Steps.Where((_, i) => i != 1)] };

        var merged = TutorialFile.Translated(spanish, shorter);

        Assert.Equal(spanish.Steps.Count, merged.Steps.Count);
        Assert.Equal(spanish.Steps[1].Text, merged.Steps[1].Text);
        Assert.Equal(other.Steps[2].Text, merged.Steps[2].Text);
    }

    [Fact]
    public void A_language_without_files_reads_in_Spanish() =>
        Assert.Equal(TutorialFile.LoadBuiltIn().Select(t => t.Title), TutorialFile.LoadBuiltIn("qps-ploc").Select(t => t.Title));

    [Fact]
    public void The_Italian_way_of_writing_a_reference_is_read() =>
        Assert.Equal(BibleReferenceParser.TryParse("juan 3:16"), BibleReferenceParser.TryParse("juan 3,16"));
}
