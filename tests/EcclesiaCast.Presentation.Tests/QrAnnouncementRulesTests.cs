using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

public class QrAnnouncementRulesTests
{
    [Theory]
    [InlineData(false, " ", "https://x.org", false, "", "Escribí un título.")]
    [InlineData(false, "Ofrendas", "  ", false, "", "Escribí el enlace o el texto del QR, o elegí uno guardado.")]
    [InlineData(true, "", "", false, "", "Escribí el enlace o el texto del QR, o elegí uno guardado.")]
    [InlineData(false, "Ofrendas", "https://x.org", true, " ", "Poné un nombre para guardar el QR.")]
    [InlineData(true, "", "https://x.org", false, "", null)]
    [InlineData(false, "Ofrendas", "https://x.org", true, "Web", null)]
    public void What_is_missing_is_said_in_order(
        bool onlyCode, string title, string content, bool keep, string name, string? problem) =>
        Assert.Equal(problem, QrAnnouncementRules.Problem(onlyCode, title, content, keep, name));

    [Fact]
    public void A_text_that_does_not_fit_in_a_code_is_refused() =>
        Assert.Equal("Es demasiado largo para un QR. Probá con un enlace más corto.",
            QrAnnouncementRules.Problem(false, "Ofrendas", new string('a', 5000), false, null));
}
