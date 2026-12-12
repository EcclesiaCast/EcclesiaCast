using EcclesiaCast.Core.Audio;

namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// Files dropped from the Explorer or the Finder: where they are taken. Both
/// windows ask here and only read the files and draw. What the program drags
/// around itself (songs, rows, media cards) is not files and never gets here.
/// </summary>
public static class FileDrops
{
    /// <summary>The media bar takes any files (images, videos, PDF…): what each one is, the import decides.</summary>
    public static bool MediaBarTakes(IReadOnlyCollection<string>? files) => files is not null;

    /// <summary>The list of audios takes the drop when at least one of the files is an audio.</summary>
    public static bool AudioListTakes(IReadOnlyCollection<string>? files) => files?.Any(AudioFiles.IsAudio) == true;
}
