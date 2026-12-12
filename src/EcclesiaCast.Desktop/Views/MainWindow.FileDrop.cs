using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using EcclesiaCast.Desktop.Controls;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// Files dropped from the Finder on the media bar (WPF's MediaPanel_DragOver,
/// _DragLeave and _Drop): a border of the accent color while they are over
/// it, and the import once the drop is over. The cards and tabs the program
/// drags itself are not files and pass by (MediaBar.Drag.cs takes them).
/// </summary>
public sealed partial class MainWindow
{
    private void AttachMediaFileDrop()
    {
        DragDrop.SetAllowDrop(MediaPanel, true);
        MediaPanel.AddHandler(DragDrop.DragEnterEvent, OnMediaFilesOver);
        MediaPanel.AddHandler(DragDrop.DragOverEvent, OnMediaFilesOver);
        MediaPanel.AddHandler(DragDrop.DragLeaveEvent, (_, _) => ClearMediaDropHighlight());
        MediaPanel.AddHandler(DragDrop.DropEvent, OnMediaFilesDropped);
    }

    /// <summary>The border shows that the files are taken there, as in WPF.</summary>
    internal bool IsMediaDropLit { get; private set; }

    private void OnMediaFilesOver(object? sender, DragEventArgs e)
    {
        if (!FileDrops.MediaBarTakes(DroppedFiles.Of(e)))
            return;

        e.DragEffects = DragDropEffects.Copy;
        e.Handled = true;
        MediaPanel.BorderBrush = (IBrush)this.FindResource("AccentBrush")!;
        MediaPanel.BorderThickness = new Thickness(2);
        IsMediaDropLit = true;
    }

    private void OnMediaFilesDropped(object? sender, DragEventArgs e)
    {
        ClearMediaDropHighlight();
        if (DroppedFiles.Of(e) is not { } files || _vm is not { } vm)
            return;

        // Out of the drop itself: a PDF opens a dialog at once, and while the
        // drop has not returned the Finder, where it came from, waits.
        Dispatcher.UIThread.Post(() => vm.ImportMediaFiles(files));
        e.DragEffects = DragDropEffects.Copy;
        e.Handled = true;
    }

    private void ClearMediaDropHighlight()
    {
        MediaPanel.ClearValue(Border.BorderBrushProperty);
        MediaPanel.ClearValue(Border.BorderThicknessProperty);
        IsMediaDropLit = false;
    }
}
