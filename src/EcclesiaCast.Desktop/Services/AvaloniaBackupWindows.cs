using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>The windows of a backup on the Mac (tanda 28o), each over the one in front.</summary>
public sealed class AvaloniaBackupWindows : IBackupWindows
{
    public bool ChooseFiles(BackupExportViewModel choice)
    {
        var window = new BackupExportWindow(choice);
        Modal.Run(window);
        return window.Accepted;
    }

    public bool ChooseWhatToRestore(BackupRestoreViewModel choice)
    {
        var window = new BackupRestoreWindow(choice);
        Modal.Run(window);
        return window.Accepted;
    }

    public bool DecideConflicts(BackupConflictsViewModel decide)
    {
        var window = new BackupConflictsWindow(decide);
        Modal.Run(window);
        return window.Accepted;
    }

    public bool RunWithProgress(string title, string heading, Action<IProgress<double>, CancellationToken> work,
        out Exception? error)
    {
        var window = new BackupProgressWindow(title, heading, work);
        Modal.Run(window);
        error = window.Error;
        return window.Finished;
    }
}
