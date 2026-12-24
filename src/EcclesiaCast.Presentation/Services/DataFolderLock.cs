using System.Globalization;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// Only one copy of the program per data folder, without anything of one
/// system (plan, section 13): a file in the folder that the open copy holds
/// for itself (<see cref="FileShare.None"/>) while it runs. A second copy over
/// the same folder cannot take it and goes away; a copy pointed at another
/// folder (ECCLESIACAST_DATA_DIR) opens next to it. The system lets go of the
/// file when the process ends, even if it dies.
/// </summary>
/// <remarks>
/// The number of the process that holds it goes in a second, plain file:
/// nobody else can read the held one (on Windows nor on a Mac, where .NET
/// holds it with <c>flock</c>). WPF does the same with a mutex and does not
/// use this: on Windows the Avalonia program takes that mutex too
/// (<c>SystemParts.LibraryLock</c>), so the two do not open over one library.
/// </remarks>
public sealed class DataFolderLock : IDisposable
{
    public const string LockFileName = "ecclesiacast.lock";
    public const string OwnerFileName = "ecclesiacast.pid";

    private readonly FileStream? _held;

    private DataFolderLock(FileStream? held) => _held = held;

    /// <summary>
    /// The lock of <paramref name="dataFolder"/>, or null when another copy
    /// has it. Waits up to <paramref name="wait"/> for it to be let go: a copy
    /// that is still closing (opened again after restoring a backup) does not
    /// make the new one give up.
    /// </summary>
    public static DataFolderLock? TryTake(string dataFolder, TimeSpan wait, int processId)
    {
        ArgumentException.ThrowIfNullOrEmpty(dataFolder);
        Directory.CreateDirectory(dataFolder);
        var path = Path.Combine(dataFolder, LockFileName);
        var until = DateTime.UtcNow + wait;
        while (true)
        {
            try
            {
                var held = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                WriteOwner(dataFolder, processId);
                return new DataFolderLock(held);
            }
            catch (IOException) when (DateTime.UtcNow < until)
            {
                Thread.Sleep(100);
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                // A folder that cannot be written to: no lock, but the program
                // still opens (and will say what it cannot save).
                return new DataFolderLock(null);
            }
        }
    }

    /// <summary>The number of the process of the copy that holds the folder, if it wrote it.</summary>
    public static int? Owner(string dataFolder)
    {
        try
        {
            var text = File.ReadAllText(Path.Combine(dataFolder, OwnerFileName)).Trim();
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    public void Dispose() => _held?.Dispose();

    private static void WriteOwner(string dataFolder, int processId)
    {
        try
        {
            File.WriteAllText(Path.Combine(dataFolder, OwnerFileName), processId.ToString(CultureInfo.InvariantCulture));
        }
        catch (IOException)
        {
            // Without the number the second copy only says where to look.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
