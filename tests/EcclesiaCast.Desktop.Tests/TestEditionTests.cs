using EcclesiaCast.Desktop.Services;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The test edition of the Windows package keeps everything in a folder of its
/// own, or does not open. Every folder here is a temporary one: the real
/// %APPDATA% is never asked for.
/// </summary>
public sealed class TestEditionTests : IDisposable
{
    private readonly string _program = Directory.CreateTempSubdirectory("ecclesiacast-programa-").FullName;
    private readonly string _appData = Directory.CreateTempSubdirectory("ecclesiacast-appdata-").FullName;

    public void Dispose()
    {
        Directory.Delete(_program, recursive: true);
        Directory.Delete(_appData, recursive: true);
    }

    private void Marker(string text) => File.WriteAllText(Path.Combine(_program, TestEdition.MarkerFile), text);

    private (string? Folder, string? Refusal) Decide(bool builtAsTest = false) =>
        TestEdition.Decide(_program, _appData, builtAsTest);

    [Fact]
    public void The_program_people_install_is_not_a_test_edition() =>
        Assert.Equal((null, null), Decide());

    [Theory]
    [InlineData("", TestEdition.DefaultName)]
    [InlineData("EcclesiaCast-Prueba\r\n", "EcclesiaCast-Prueba")]
    [InlineData("EcclesiaCast-Domingo_2", "EcclesiaCast-Domingo_2")]
    public void The_marker_gives_a_folder_of_its_own(string text, string name)
    {
        Marker(text);

        var (folder, refusal) = Decide();

        Assert.Null(refusal);
        Assert.Equal(Path.Combine(_appData, name), folder);
        Assert.True(Directory.Exists(folder));
        Assert.Empty(Directory.GetFiles(folder!));
    }

    [Fact]
    public void A_build_made_as_a_test_stays_one_without_the_marker() =>
        Assert.Equal(Path.Combine(_appData, TestEdition.DefaultName), Decide(builtAsTest: true).Folder);

    [Theory]
    [InlineData("EcclesiaCast")]
    [InlineData("ecclesiacast")]
    [InlineData("EcclesiaCast.")]
    [InlineData("EcclesiaCast-")]
    [InlineData("EcclesiaCast-x\\..\\EcclesiaCast")]
    [InlineData("..")]
    [InlineData("C:\\Users\\alguien\\AppData\\Roaming\\EcclesiaCast")]
    [InlineData("EcclesiaCast-Prueba\nEcclesiaCast")]
    [InlineData("Otra")]
    public void A_name_that_could_reach_the_real_library_does_not_open(string name)
    {
        Marker(name);

        var (folder, refusal) = Decide();

        Assert.Null(folder);
        Assert.NotNull(refusal);
        Assert.Empty(Directory.GetFileSystemEntries(_appData));
    }

    [Fact]
    public void A_folder_that_can_not_be_used_does_not_open()
    {
        Marker(string.Empty);
        File.WriteAllText(Path.Combine(_appData, TestEdition.DefaultName), "a file where the folder goes");

        var (folder, refusal) = Decide();

        Assert.Null(folder);
        Assert.NotNull(refusal);
    }

    [Fact]
    public void A_marker_that_can_not_be_read_does_not_open()
    {
        Directory.CreateDirectory(Path.Combine(_program, TestEdition.MarkerFile));

        var (folder, refusal) = Decide();

        Assert.Null(folder);
        Assert.NotNull(refusal);
    }

    [Fact]
    public void Downloads_and_caches_stay_in_the_test_folder_and_the_helpers_are_shared()
    {
        var system = new EcclesiaCast.Platform.Mac.MacPlatformPaths();
        var test = Path.Combine(_appData, TestEdition.DefaultName);

        var paths = new TestEditionPaths(system, test);

        Assert.All(
            new[] { paths.DataFolder, paths.DownloadsFolder, paths.MusicFolder, paths.AudioCacheFolder, paths.LightCopiesFolder },
            folder => Assert.StartsWith(test, folder, StringComparison.Ordinal));
        Assert.Equal(system.ToolsFolder, paths.ToolsFolder);
        Assert.Equal(system.ModelsFolder, paths.ModelsFolder);
    }
}
