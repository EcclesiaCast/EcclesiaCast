using EcclesiaCast.Core.Media;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// A copy of the church's library restored in a test edition: its paths still
/// name files of the installed program, and nothing done here may take them away.
/// </summary>
public sealed class TestEditionLibraryTests : IDisposable
{
    private readonly ViewModelWorld _world = new();

    public void Dispose()
    {
        PlatformServices.IsTestEdition = false;
        _world.Dispose();
    }

    [Theory]
    [InlineData("documents/abc/pagina-001.png", MediaType.Image)]
    [InlineData("gifs/vela.mp4", MediaType.Video)]
    [InlineData("imagenes-web/cruz.png", MediaType.Image)]
    [InlineData("fondos-de-ejemplo/Aurora.mp4", MediaType.Video)]
    [InlineData("medios/coro.mp4", MediaType.Video)]
    public void Taking_out_an_item_deletes_the_file_only_when_it_is_of_this_copy(string file, MediaType type)
    {
        var vm = _world.Build();
        var own = PlatformServices.Paths.DataFolder;
        // As «EcclesiaCast-Prueba» next to «EcclesiaCast»: one name begins with the other.
        var church = own[..^1];
        var theirs = Put(church, file);
        var poster = Put(church, "thumbnails/a.png");
        var item = _world.Media.Add(new MediaItem { Name = "x", Path = theirs, Type = type, ThumbnailPath = poster });

        vm.DeleteMediaCommand.Execute(item);

        Assert.DoesNotContain(_world.Media.GetAll(), m => m.Id == item.Id);
        Assert.True(File.Exists(theirs));
        Assert.True(File.Exists(poster));

        // The same with a file of its own, so the test would notice if nothing were ever deleted.
        if (file.StartsWith("medios", StringComparison.Ordinal))
            return;
        var ours = Put(own, file);
        vm.DeleteMediaCommand.Execute(_world.Media.Add(new MediaItem { Name = "y", Path = ours, Type = type }));
        Assert.False(File.Exists(ours));
    }

    [Fact]
    public void The_posters_of_the_installed_program_are_neither_deleted_nor_swept()
    {
        _world.Build();
        var own = Path.Combine(PlatformServices.Paths.DataFolder, "thumbnails");
        var theirs = Put(PlatformServices.Paths.DataFolder[..^1], "thumbnails/a.png");
        var orphan = Put(PlatformServices.Paths.DataFolder, "thumbnails/b.png");
        File.SetLastWriteTimeUtc(theirs, DateTime.UtcNow.AddDays(-1));
        File.SetLastWriteTimeUtc(orphan, DateTime.UtcNow.AddDays(-1));

        ThumbnailFiles.Delete(own, theirs);
        ThumbnailFiles.DeleteOrphans(own, []);

        Assert.True(File.Exists(theirs));
        Assert.False(File.Exists(orphan));
    }

    [Fact]
    public void The_phone_control_never_takes_the_port_of_the_installed_program()
    {
        Assert.Equal(("remote.port", 8080), (MainViewModel.RemotePortKey, MainViewModel.FirstRemotePort));

        PlatformServices.IsTestEdition = true;

        // A taken port tries the nine after it: the two ranges must not touch.
        Assert.True(MainViewModel.FirstRemotePort >= 8090);
        Assert.NotEqual("remote.port", MainViewModel.RemotePortKey);
    }

    private static string Put(string folder, string file)
    {
        var path = Path.Combine(folder, file.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "x");
        return path;
    }
}
