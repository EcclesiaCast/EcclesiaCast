using System.IO;
using EcclesiaCast.Core.Diagnostics;
using Serilog;

namespace EcclesiaCast.App.Services;

/// <summary>Says clearly that a disk is almost full, before something fails for it.</summary>
public static class DiskSpaceWarning
{
    /// <summary>
    /// The words for the operator when the disk of the library or the one of
    /// Windows' temporary files is low; null when there is room (or it can not
    /// be known, as with a network folder).
    /// </summary>
    public static string? Check()
    {
        foreach (var folder in new[] { App.DataDir, Path.GetTempPath() })
        {
            try
            {
                var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(folder))!);
                if (DiskSpace.IsLow(drive.AvailableFreeSpace))
                    return $"Quedan sólo {DiskSpace.Describe(drive.AvailableFreeSpace)} libres en el disco {drive.Name} "
                        + "Con tan poco espacio el programa puede fallar al guardar o al bajar fondos. "
                        + "Liberá espacio (vaciar la papelera y las descargas suele alcanzar).";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Log.Debug(ex, "No se pudo ver el espacio libre de {Folder}", folder);
            }
        }

        return null;
    }
}
