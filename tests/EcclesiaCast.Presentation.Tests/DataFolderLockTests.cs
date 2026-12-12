using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// One copy per data folder (batch 22b, point 9), with temporary folders and
/// without opening any program.
/// </summary>
public sealed class DataFolderLockTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "ec-lock-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private string Folder(string name) => Path.Combine(_root, name);

    [Fact]
    public void A_second_lock_on_the_same_folder_does_not_get_in()
    {
        using var first = DataFolderLock.TryTake(Folder("a"), TimeSpan.Zero, 111);
        Assert.NotNull(first);

        var second = DataFolderLock.TryTake(Folder("a"), TimeSpan.FromMilliseconds(300), 222);

        Assert.Null(second);
        // The second one knows which process has it, to bring it to the front.
        Assert.Equal(111, DataFolderLock.Owner(Folder("a")));
    }

    [Fact]
    public async Task A_lock_that_is_let_go_lets_in_the_one_that_waits()
    {
        var first = DataFolderLock.TryTake(Folder("a"), TimeSpan.Zero, 111)!;
        var letGo = Task.Run(async () =>
        {
            await Task.Delay(300);
            first.Dispose();
        });

        using var second = DataFolderLock.TryTake(Folder("a"), TimeSpan.FromSeconds(5), 222);
        await letGo;

        Assert.NotNull(second);
        Assert.Equal(222, DataFolderLock.Owner(Folder("a")));
    }

    [Fact]
    public void Two_different_folders_both_get_in()
    {
        using var first = DataFolderLock.TryTake(Folder("a"), TimeSpan.Zero, 111);
        using var other = DataFolderLock.TryTake(Folder("b"), TimeSpan.Zero, 222);

        Assert.NotNull(first);
        Assert.NotNull(other);
    }

    [Fact]
    public void The_notice_says_where_the_open_copy_is_on_each_system()
    {
        Assert.Equal("EcclesiaCast ya está abierto. Buscalo en el Dock.",
            Platform.SystemTexts.AlreadyOpen(Platform.PlatformSystem.Mac));
        // The same words as WPF's own notice (App.xaml.cs).
        Assert.Equal("EcclesiaCast ya está abierto. Buscalo en la barra de tareas.",
            Platform.SystemTexts.AlreadyOpen(Platform.PlatformSystem.Windows));
    }

    [Fact]
    public void Without_a_number_written_nobody_is_named()
    {
        Assert.Null(DataFolderLock.Owner(Folder("nada")));
    }
}
