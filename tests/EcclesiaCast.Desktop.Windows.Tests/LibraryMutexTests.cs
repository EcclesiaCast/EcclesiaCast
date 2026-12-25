using System.Security.AccessControl;
using System.Security.Principal;
using EcclesiaCast.Platform.Windows;

namespace EcclesiaCast.Desktop.Windows.Tests;

/// <summary>The mark both interfaces leave on the library they have open, over folders that do not exist.</summary>
public sealed class LibraryMutexTests
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ec-mutex-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void The_name_is_the_one_of_the_versions_already_installed()
    {
        // The first 12 of the SHA-256 of «c:\datos\ecclesiacast», as WPF has always made it.
        Assert.Equal(@"Local\EcclesiaCast-A1E7EE02AFCC", LibraryMutex.NameOf(@"C:\Datos\EcclesiaCast"));
        Assert.Equal(LibraryMutex.NameOf(@"C:\Datos\EcclesiaCast"), LibraryMutex.NameOf(@"c:\datos\otra\..\ECCLESIACAST"));
    }

    [Fact]
    public void While_one_has_the_library_the_other_does_not_get_in()
    {
        // The WPF program, in another thread: the same one could take it twice.
        using var open = new ManualResetEventSlim();
        using var close = new ManualResetEventSlim();
        var wpf = new Thread(() =>
        {
            using var mutex = new Mutex(initiallyOwned: false, LibraryMutex.NameOf(_folder));
            mutex.WaitOne();
            open.Set();
            close.Wait(TimeSpan.FromSeconds(60));
            mutex.ReleaseMutex();
        });
        wpf.Start();
        Assert.True(open.Wait(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken));

        Assert.Null(LibraryMutex.TryTake(_folder, TimeSpan.Zero));
        // Another library is another matter.
        using (var other = LibraryMutex.TryTake(_folder + "-otra", TimeSpan.Zero))
            Assert.NotNull(other);

        close.Set();
        using var mine = LibraryMutex.TryTake(_folder, TimeSpan.FromSeconds(30));
        Assert.NotNull(mine);
        wpf.Join();
    }

    /// <summary>The other copy was opened as administrator: this one says it is open, it does not fall.</summary>
    [Fact]
    public void One_that_cannot_be_looked_at_counts_as_taken()
    {
        var nobody = new MutexSecurity();
        nobody.AddAccessRule(new MutexAccessRule(
            new SecurityIdentifier(WellKnownSidType.WorldSid, null), MutexRights.FullControl, AccessControlType.Deny));
        using var elevated = MutexAcl.Create(initiallyOwned: false, LibraryMutex.NameOf(_folder), out _, nobody);

        Assert.Null(LibraryMutex.TryTake(_folder, TimeSpan.Zero));
    }

    [Fact]
    public void One_left_by_a_copy_that_died_is_taken()
    {
        // Held here, so that the mark still exists once its owner is gone.
        using var kept = new Mutex(initiallyOwned: false, LibraryMutex.NameOf(_folder));
        var dead = new Thread(() => kept.WaitOne());
        dead.Start();
        dead.Join();

        using var mine = LibraryMutex.TryTake(_folder, TimeSpan.FromSeconds(30));

        Assert.NotNull(mine);
    }
}
