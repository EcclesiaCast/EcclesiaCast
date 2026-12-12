using Avalonia.Input;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The files of a drop from the Finder (or the Explorer), as paths. Only real
/// files count: the songs, rows and media the program drags around itself go
/// in their own formats (<see cref="RowDrag"/>, <c>PlaylistDrag</c>) and pass
/// through untouched. Where they are taken is <c>FileDrops</c>' (common).
/// </summary>
public static class DroppedFiles
{
    /// <summary>The paths of the files, or null when what is dragged is not files.</summary>
    public static IReadOnlyList<string>? Of(DragEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (!e.DataTransfer.Contains(DataFormat.File) || e.DataTransfer.TryGetFiles() is not { } items)
            return null;

        List<string> paths = [.. items.Select(item => item.Path)
            .Where(path => path.IsFile)
            .Select(path => path.LocalPath)];
        return paths.Count > 0 ? paths : null;
    }
}
