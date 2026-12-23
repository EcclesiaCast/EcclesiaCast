using EcclesiaCast.Core.Spelling;

namespace EcclesiaCast.Core.Tests.Spelling;

/// <summary>Which words the spelling checker looks at.</summary>
public sealed class SpellingTextTests
{
    private static string Words(string text) =>
        string.Join("|", SpellingText.Words(text).Select(w => text.Substring(w.Start, w.Length)));

    [Theory]
    [InlineData("¡Señor, tú eres mi canción!", "Señor|tú|eres|mi|canción")]
    [InlineData("¿Quién como Él? «Pingüino» —dijo— (ñandú)…", "Quién|como|Él|Pingüino|dijo|ñandú")]
    [InlineData("teórico-práctico", "teórico|práctico")]
    [InlineData("O'Higgins y pa' O’Higgins", "O'Higgins|pa|O’Higgins")]
    // What Windows' checker leaves alone in WPF.
    [InlineData("x2 2x abc123 15hs 1ª Juan 3:16", "Juan")]
    [InlineData("SANTO SANTO es el IASD", "es|el")]
    [InlineData("mirá www.iglesia.org, https://iglesia.org/algo y (hola@iglesia.org) #jesus iglesia.com.ar/hoy", "mirá")]
    [InlineData("a e y o", "")]
    // A full stop without its space is no link.
    [InlineData("fin.Pero sigue", "fin|Pero|sigue")]
    public void The_words_of_a_text(string text, string expected) => Assert.Equal(expected, Words(text));

    [Theory]
    [InlineData("[Coro]\nSanto\n[Estrofa 1]\nDigno", "Santo|Digno")]
    [InlineData("  [Pre-coro x2]  \r\nSanto", "Santo")]
    [InlineData("C G/B Am7 F#m\nSanto es", "Santo|es")]
    [InlineData("Do  Sol/Si  Lam7 | Fa#m\nSanto", "Santo")]
    [InlineData("[G]Santo es [Am7]El que", "Santo|es|El|que")]
    // Words that are also notes, in a line of words.
    [InlineData("La fe mi sol", "La|fe|mi|sol")]
    // Brackets with something else on the line are not a label.
    [InlineData("[todos] cantamos", "todos|cantamos")]
    public void Labels_and_chords_are_not_words(string text, string expected) => Assert.Equal(expected, Words(text));

    [Fact]
    public void Only_the_lines_asked_for_whole()
    {
        const string text = "uno dos\ntres cuatro\ncinco";
        var words = SpellingText.Words(text, new TextRange(text.IndexOf("res", StringComparison.Ordinal), 1));
        Assert.Equal(["tres", "cuatro"], words.Select(w => text.Substring(w.Start, w.Length)));
        Assert.Equal(text.IndexOf("tres", StringComparison.Ordinal), words[0].Start);
    }

    /// <summary>Text pasted on a Mac may bring its accents apart: one word all the same.</summary>
    [Fact]
    public void An_accent_apart_is_part_of_its_letter()
    {
        var apart = "canción".Normalize(System.Text.NormalizationForm.FormD);
        var word = Assert.Single(SpellingText.Words(apart));
        Assert.Equal(apart.Length, word.Length);
        Assert.Equal("canción", SpellingText.Plain(apart));
        Assert.Equal("O'Higgins", SpellingText.Plain("O’Higgins"));
    }
}
