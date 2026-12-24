using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Presentation.Platform;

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

    [Theory]
    [InlineData(null)]
    [InlineData("thumbnails")]
    public void A_link_to_the_real_folder_does_not_open(string? inside)
    {
        // A junction: Windows makes it without asking for an administrator.
        if (!OperatingSystem.IsWindows())
            return;

        Marker(string.Empty);
        var real = Directory.CreateDirectory(Path.Combine(_appData, "EcclesiaCast", "thumbnails"));
        File.WriteAllText(Path.Combine(real.FullName, "a.png"), "x");
        var link = Path.Combine(_appData, TestEdition.DefaultName);
        if (inside is not null)
        {
            Directory.CreateDirectory(link);
            link = Path.Combine(link, inside);
        }

        using (var make = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                   "cmd.exe", $"/c mklink /J \"{link}\" \"{real.FullName}\"") { CreateNoWindow = true, UseShellExecute = false })!)
            make.WaitForExit();
        Assert.True(Directory.Exists(link));

        var (folder, refusal) = Decide();
        // Only the link goes, before the folders are cleaned up.
        Directory.Delete(link);

        Assert.Null(folder);
        Assert.Contains(link, refusal);
        Assert.True(File.Exists(Path.Combine(real.FullName, "a.png")));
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
    public void Everything_it_writes_stays_in_the_test_folder_helpers_included()
    {
        var test = Path.Combine(_appData, TestEdition.DefaultName);

        var paths = new TestEditionPaths(new ChurchPaths(Path.Combine(_appData, "EcclesiaCast")), test);

        Assert.All(
            new[]
            {
                paths.DataFolder, paths.DownloadsFolder, paths.MusicFolder, paths.AudioCacheFolder,
                paths.LightCopiesFolder, paths.ToolsFolder, paths.ModelsFolder,
            },
            folder => Assert.StartsWith(test, folder, StringComparison.Ordinal));
    }

    [Fact]
    public void The_speech_model_of_the_church_is_only_read_and_never_downloaded_over()
    {
        var church = new ChurchPaths(Path.Combine(_appData, "EcclesiaCast"));
        var test = Path.Combine(_appData, TestEdition.DefaultName);
        var paths = new TestEditionPaths(church, test);
        Directory.CreateDirectory(church.ModelsFolder);

        // Half a download of the other program is not a model to share.
        File.WriteAllText(Path.Combine(church.ModelsFolder, TestEditionPaths.SpeechModel + ".part"), "x");
        Assert.StartsWith(test, paths.ModelsFolder, StringComparison.Ordinal);

        File.WriteAllText(Path.Combine(church.ModelsFolder, TestEditionPaths.SpeechModel), "x");
        Assert.Equal(church.ModelsFolder, paths.ModelsFolder);

        // Its own download began: it ends in its own folder too.
        Directory.CreateDirectory(Path.Combine(test, "modelos"));
        Assert.StartsWith(test, paths.ModelsFolder, StringComparison.Ordinal);
    }

    /// <summary>The folders of the installed program, somewhere temporary.</summary>
    private sealed class ChurchPaths(string root) : IPlatformPaths
    {
        public string DataFolder => root;
        public string DownloadsFolder => Path.Combine(root, "Videos");
        public string MusicFolder => Path.Combine(root, "Music");
        public string AudioCacheFolder => Path.Combine(root, "audio-youtube");
        public string ToolsFolder => Path.Combine(root, "tools");
        public string ModelsFolder => Path.Combine(root, "modelos");
        public string LightCopiesFolder => Path.Combine(root, "copias-livianas");
        public string BundledFolder => root;
        public string SoftouchFolder => root;
        public IReadOnlyList<string> DocumentFolders => [];
    }
}
