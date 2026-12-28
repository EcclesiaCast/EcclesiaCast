using System.Globalization;
using EcclesiaCast.Core.Localization;
using EcclesiaCast.Core.Ui;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.Tests;

[Collection("language")]
public class LanguageFormatsTests
{
    private static readonly DateTime Day = new(2026, 12, 26, 17, 30, 0);

    [Theory]
    [InlineData("en", "Deleted on 12/26/2026 5:30 PM · ", "1.5")]
    [InlineData("it", "26/12/2026 17:30", "1,5")]
    [InlineData("pt-BR", "26/12/2026 17:30", "1,5")]
    public void Dates_and_numbers_follow_the_language(string language, string date, string number)
    {
        try
        {
            UiLanguage.Apply(language);

            Assert.Contains(date, string.Format(Textos.Papelera_BorradaEl, Day).Replace('\u202f', ' ').Replace('\u00a0', ' '));
            Assert.Equal(number, 1.5.ToString("0.#"));
            // A number typed with either mark is still read.
            Assert.True(NumberText.TryParse("1,5", out var comma) && comma == 1.5);
            Assert.True(NumberText.TryParse("1.5", out var point) && point == 1.5);
        }
        finally
        {
            UiLanguage.Apply("es");
        }
    }

    [Fact]
    public void Spanish_goes_back_to_the_formats_of_the_computer()
    {
        var before = CultureInfo.CurrentCulture;
        UiLanguage.Apply("en");
        UiLanguage.Apply("es");

        Assert.Equal(before, CultureInfo.CurrentCulture);
        Assert.Null(Say.Formats);
        Assert.Equal("Borrada el 26/12/2026 17:30 · ", string.Format(CultureInfo.GetCultureInfo("es-AR"), Textos.Papelera_BorradaEl, Day));
    }
}
