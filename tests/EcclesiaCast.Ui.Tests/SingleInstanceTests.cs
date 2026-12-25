using System.IO;
using System.Security.AccessControl;
using EcclesiaCast.App.Services;
using EcclesiaCast.Platform.Windows;

namespace EcclesiaCast.Ui.Tests;

public class SingleInstanceTests
{
    private static string Folder() => Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    /// <summary>As a copy opened as administrator: its mark cannot even be looked at.</summary>
    [Fact]
    public void A_copy_that_does_not_let_itself_be_looked_at_counts_as_open()
    {
        var folder = Folder();
        using var theirs = MutexAcl.Create(false, LibraryMutex.NameOf(folder), out _, new MutexSecurity());

        Assert.False(SingleInstance.TryAcquire(folder, TimeSpan.Zero));
    }

    [Fact]
    public void The_second_copy_is_told_and_another_folder_is_not()
    {
        var folder = Folder();
        using var taken = new ManualResetEventSlim();
        using var done = new ManualResetEventSlim();
        var first = new Thread(() =>
        {
            using var theirs = new Mutex(true, LibraryMutex.NameOf(folder));
            taken.Set();
            done.Wait();
            theirs.ReleaseMutex();
        });
        first.Start();
        taken.Wait();
        try
        {
            Assert.False(SingleInstance.TryAcquire(folder, TimeSpan.Zero));
            Assert.True(SingleInstance.TryAcquire(Folder(), TimeSpan.Zero));
        }
        finally
        {
            done.Set();
            first.Join();
        }
    }
}
