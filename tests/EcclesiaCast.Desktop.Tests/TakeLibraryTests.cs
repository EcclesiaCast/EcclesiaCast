namespace EcclesiaCast.Desktop.Tests;

/// <summary>One copy per library, also with the WPF program, in a temporary folder and without opening either.</summary>
public sealed class TakeLibraryTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("ecclesiacast-library-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void A_library_open_in_the_other_interface_is_left_alone()
    {
        var taken = new SystemParts { LibraryLock = (_, _) => null };

        Assert.Null(Program.TakeLibrary(_folder, taken, TimeSpan.Zero));

        // Not even its own files were put there.
        Assert.Empty(Directory.GetFileSystemEntries(_folder));
    }

    [Fact]
    public void The_mark_of_the_system_is_taken_and_let_go_with_the_library()
    {
        var mark = new Mark();
        string? asked = null;
        var parts = new SystemParts { LibraryLock = (folder, _) => { asked = folder; return mark; } };

        using (var library = Program.TakeLibrary(_folder, parts, TimeSpan.Zero))
        {
            Assert.NotNull(library);
            Assert.Equal(_folder, asked);
            Assert.False(mark.LetGo);

            // Another copy of this same interface gives its mark back.
            var second = new Mark();
            Assert.Null(Program.TakeLibrary(_folder, new SystemParts { LibraryLock = (_, _) => second }, TimeSpan.Zero));
            Assert.True(second.LetGo);
        }

        Assert.True(mark.LetGo);
    }

    [Fact]
    public void Where_the_system_has_no_mark_its_own_is_enough()
    {
        using var first = Program.TakeLibrary(_folder, SystemParts.None, TimeSpan.Zero);

        Assert.NotNull(first);
        Assert.Null(Program.TakeLibrary(_folder, SystemParts.None, TimeSpan.Zero));
    }

    private sealed class Mark : IDisposable
    {
        public bool LetGo { get; private set; }

        public void Dispose() => LetGo = true;
    }
}
