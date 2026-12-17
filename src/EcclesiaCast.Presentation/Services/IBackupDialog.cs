namespace EcclesiaCast.Presentation.Services;

/// <summary>Saving the whole library to a file, and putting one back.</summary>
public interface IBackupDialog
{
    void SaveBackup();

    void RestoreBackup();

    /// <summary>
    /// Asks for a folder and points the library at the missing files found
    /// there. True when something changed and the lists have to be reloaded.
    /// </summary>
    bool FindMissingFiles();
}
