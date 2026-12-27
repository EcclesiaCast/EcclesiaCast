using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Core.Ui;
using EcclesiaCast.Data.Persistence;
using EcclesiaCast.Presentation.Strings;
using EcclesiaCast.Presentation.ViewModels;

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

    [Fact]
    public void Messages_lists_and_shortcuts_name_them_in_the_language()
    {
        try
        {
            UiLanguage.Apply("en");

            Assert.Equal("Backgrounds", FactoryNames.Tab("Fondos"));
            Assert.Equal("Jóvenes", FactoryNames.Tab("Jóvenes"));
            Assert.Equal("Songs", FactoryNames.Name(FactoryKind.Theme, "Canciones"));

            // The tab chosen by its shown name is still the saved one; a tab of the user's wins.
            Assert.Equal("Fondos", FactoryNames.SavedTab("Backgrounds", ["Fondos", "Anuncios"]));
            Assert.Equal("Backgrounds", FactoryNames.SavedTab("Backgrounds", ["Fondos", "Backgrounds"]));
            Assert.Equal("Jóvenes", FactoryNames.SavedTab(" Jóvenes ", ["Fondos"]));
            Assert.Contains("Backgrounds", MediaTabRuleForm.Title("Fondos"));
            Assert.Contains("Singers", CustomShortcutsName("Cantantes"));
            Assert.Contains("Los del viernes", CustomShortcutsName("Los del viernes"));

            var backup = new BackupConflictsViewModel(
                [new RestoreConflict { Kind = ConflictKind.Media, SourceId = 1, TargetId = 1, Identical = false, Name = "Olas", Tab = "Fondos" },
                 new RestoreConflict { Kind = ConflictKind.Song, SourceId = 2, TargetId = 2, Identical = false, Name = "Sublime gracia" }],
                new Dictionary<string, string>());
            Assert.Equal(["All (2)", "Songs (1)", "Backgrounds (1)"], backup.KindOptions.Select(o => o.Text));
            Assert.EndsWith("Backgrounds", backup.Rows[0].KindName);
        }
        finally
        {
            UiLanguage.Apply("es");
        }

        static string CustomShortcutsName(string layout) => ShortcutCatalog.ForStageLayout(layout).ToString();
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
