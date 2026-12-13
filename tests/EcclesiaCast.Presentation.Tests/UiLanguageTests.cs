using System.Globalization;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>Which language the program opens in, and the pseudo-language (docs/plan-idiomas.md, section 3).</summary>
public class UiLanguageTests
{
    [Theory]
    // Nothing chosen: the system's, any Portuguese is Brazil's; another one, Spanish.
    [InlineData(null, "es-AR", "es")]
    [InlineData(null, "es-MX", "es")]
    [InlineData(null, "pt-BR", "pt-BR")]
    [InlineData(null, "pt-PT", "pt-BR")]
    [InlineData(null, "en-US", "en")]
    [InlineData(null, "en-GB", "en")]
    [InlineData(null, "it-IT", "it")]
    [InlineData(null, "fr-FR", "es")]
    [InlineData(null, "", "es")]
    // What was chosen in «Ajustes» wins; something unknown counts as nothing.
    [InlineData("it", "en-US", "it")]
    [InlineData("es", "pt-BR", "es")]
    [InlineData("de", "en-US", "en")]
    [InlineData("qps-ploc", "es-AR", "qps-ploc")]
    public void The_language_is_the_chosen_one_or_the_systems_or_spanish(string? saved, string system, string expected) =>
        Assert.Equal(expected, UiLanguage.Choose(saved, CultureInfo.GetCultureInfo(system)));

    [Fact]
    public void The_offered_languages_are_spanish_first_and_never_the_pseudo_language()
    {
        Assert.Equal(["es", "pt-BR", "en", "it"], UiLanguage.Offered.Select(l => l.Code));
        Assert.DoesNotContain(UiLanguage.Offered, l => l.Code == UiLanguage.Pseudo);
    }

    [Theory]
    [InlineData("General", "[Ĝëñëŕãľ ~~~]")]
    [InlineData("Página {0} de {1}", "[Páĝïñã {0} đë {1} ~~~~~~]")]
    [InlineData("Sí", "[Ší ~~]")]
    public void The_pseudo_language_marks_and_lengthens_the_text_and_keeps_the_places(string spanish, string expected) =>
        Assert.Equal(expected, PseudoLanguage.Of(spanish));

    [Fact]
    public void Until_the_program_chooses_the_texts_are_spanish() =>
        Assert.Equal("General", Textos.Ajustes_General);
}
