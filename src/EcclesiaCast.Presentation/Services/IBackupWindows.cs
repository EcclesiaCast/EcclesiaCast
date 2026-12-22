using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The windows of a backup, as each system draws them. Every one waits for
/// the operator and says whether they went on.
/// </summary>
public interface IBackupWindows
{
    /// <summary>Which files go inside the copy (WPF's BackupExportWindow).</summary>
    bool ChooseFiles(BackupExportViewModel choice);

    /// <summary>What comes back and whether it is added or takes the place of what is here (BackupRestoreWindow).</summary>
    bool ChooseWhatToRestore(BackupRestoreViewModel choice);

    /// <summary>What to do with what the library already has by the same name (BackupConflictsWindow).</summary>
    bool DecideConflicts(BackupConflictsViewModel decide);

    /// <summary>
    /// Runs <paramref name="work"/> away from the window with a bar and
    /// «Cancelar» (BackupProgressWindow). True when it finished; false when it
    /// was cancelled or failed, and then <paramref name="error"/> says why
    /// (null when cancelled).
    /// </summary>
    bool RunWithProgress(string title, string heading, Action<IProgress<double>, CancellationToken> work,
        out Exception? error);
}
