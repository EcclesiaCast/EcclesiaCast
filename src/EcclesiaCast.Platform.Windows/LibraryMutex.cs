using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace EcclesiaCast.Platform.Windows;

/// <summary>
/// The mark that a copy of the program is open over a data folder, the same
/// for the WPF program (which has always used it) and the Avalonia one on
/// Windows: both would write in one library. The data folder is part of the
/// name, so a test build with ECCLESIACAST_DATA_DIR still runs next to the
/// real one.
/// </summary>
public static class LibraryMutex
{
    /// <summary>Never to be changed: the versions already installed look for this very name.</summary>
    public static string NameOf(string dataDir)
    {
        var hash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(dataDir).ToLowerInvariant())))[..12];
        return $"Local\\EcclesiaCast-{hash}";
    }

    /// <summary>
    /// The mark of the folder, or null when another copy, of either interface,
    /// has it. It has to be let go by the thread that took it; if the process
    /// dies, Windows lets go of it.
    /// </summary>
    public static IDisposable? TryTake(string dataDir, TimeSpan wait)
    {
        Mutex? mutex = null;
        try
        {
            mutex = new Mutex(initiallyOwned: false, NameOf(dataDir));
            if (mutex.WaitOne(wait))
                return new Held(mutex);
        }
        catch (AbandonedMutexException)
        {
            // The previous copy was killed: the mark is ours now.
            return new Held(mutex!);
        }
        catch (UnauthorizedAccessException)
        {
            // A copy opened as administrator has it, and does not let this one look.
        }

        mutex?.Dispose();
        return null;
    }

    private sealed class Held(Mutex mutex) : IDisposable
    {
        public void Dispose()
        {
            mutex.ReleaseMutex();
            mutex.Dispose();
        }
    }
}
