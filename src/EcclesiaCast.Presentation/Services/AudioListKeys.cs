using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Presentation.Services;

/// <summary>The keys the list of audios of the Music tab does something with.</summary>
public enum AudioListKey
{
    Enter,

    /// <summary>Supr (on a Mac keyboard, fn + borrar).</summary>
    Delete,
}

/// <summary>
/// The keys and the double click of the list of audios, the same on Windows
/// and on the Mac: Enter plays the chosen audio, Supr takes it out of the list
/// (the file stays), a double click plays the one under the pointer. Each
/// window only says which key it was, read before the list moves its choice.
/// </summary>
public static class AudioListKeys
{
    /// <summary>True when the list used the key, so the window stops it there.</summary>
    public static bool Press(MainViewModel vm, AudioListKey key)
    {
        switch (key)
        {
            case AudioListKey.Enter when vm.SelectedAudio is { } track:
                vm.PlayAudioCommand.Execute(track);
                return true;
            case AudioListKey.Delete:
                vm.RemoveAudioCommand.Execute(null);
                return true;
            default:
                return false;
        }
    }

    /// <summary>A double click on a row: that audio plays.</summary>
    public static void DoubleClick(MainViewModel vm, AudioTrackItem track) => vm.PlayAudioCommand.Execute(track);
}
