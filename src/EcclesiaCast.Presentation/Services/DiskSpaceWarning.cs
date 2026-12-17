using System.IO;
using EcclesiaCast.Core.Diagnostics;
using EcclesiaCast.Presentation.Strings;
using Serilog;

namespace EcclesiaCast.Presentation.Services;

/// <summary>Says clearly that a disk is almost full, before something fails for it.</summary>
public static class DiskSpaceWarning
{
    /// <summary>The title of the notice that shows <see cref="Check"/>'s words.</summary>
    public static string Title => Textos.Aviso_PocoEspacio_Titulo;

    /// <summary>
    /// The words for the operator when the disk of the library or the one of
    /// the system's temporary files is low; null when there is room (or it can
    /// not be known, as with a network folder).
    /// </summary>
    public static string? Check() => Check(PlatformServices.PathsIfSet?.DataFolder);

    /// <inheritdoc cref="Check()"/>
    public static string? Check(string? dataFolder)
    {
        foreach (var folder in new[] { dataFolder, Path.GetTempPath() }.OfType<string>())
        {
            try
            {
                var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(folder))!);
                if (DiskSpace.IsLow(drive.AvailableFreeSpace))
                    return string.Format(Textos.Aviso_PocoEspacio, DiskSpace.Describe(drive.AvailableFreeSpace), drive.Name);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Log.Debug(ex, "No se pudo ver el espacio libre de {Folder}", folder);
            }
        }

        return null;
    }
}
