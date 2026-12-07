namespace EcclesiaCast.Core.Diagnostics;

/// <summary>When a disk is so full that it is worth saying.</summary>
public static class DiskSpace
{
    /// <summary>A video background can weigh a couple of hundred megabytes.</summary>
    public const long LowBytes = 500L * 1024 * 1024;

    public static bool IsLow(long freeBytes) => freeBytes < LowBytes;

    public static string Describe(long freeBytes) => $"{Math.Max(0, freeBytes) / (1024 * 1024)} MB";
}
