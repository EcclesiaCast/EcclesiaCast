using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.Tests;

[Collection("language")]
public class FactoryNamesTests
{
    [Fact]
    public void In_Spanish_every_name_of_the_program_reads_as_it_is_saved()
    {
        UiLanguage.Apply("es");

        foreach (var kind in Enum.GetValues<FactoryKind>())
        {
            Assert.NotEmpty(FactoryNames.Of(kind));
            Assert.All(FactoryNames.Of(kind), name => Assert.Equal(name, FactoryNames.Name(kind, name)));
        }
    }

    [Theory]
    [InlineData("pt-BR", "Cantores")]
    [InlineData("en", "Singers")]
    [InlineData("it", "Cantanti")]
    public void Each_language_has_them_all_and_leaves_the_user_s_names(string language, string singers)
    {
        try
        {
            UiLanguage.Apply(language);

            foreach (var kind in Enum.GetValues<FactoryKind>())
                Assert.All(FactoryNames.Of(kind), name => Assert.DoesNotContain("⟦", FactoryNames.Name(kind, name)));
            Assert.Equal(singers, FactoryNames.Name(FactoryKind.Stage, "Cantantes"));
            Assert.Equal("Cantantes del domingo", FactoryNames.Name(FactoryKind.Stage, "Cantantes del domingo"));
        }
        finally
        {
            UiLanguage.Apply("es");
        }
    }
}
