namespace EcclesiaCast.Presentation.Platform;

/// <summary>The volume keys of the computer.</summary>
public enum ComputerVolume { Down, Up, Mute }

/// <summary>What another player (Spotify, the browser…) says it is playing.</summary>
public sealed record PlayingTrack(string Title, string Artist, string Source, byte[]? Cover);

/// <summary>Where it is in it. A <see cref="Length"/> of zero means the player does not say.</summary>
public sealed record PlayingProgress(TimeSpan Position, TimeSpan Length, bool Playing);

/// <summary>
/// What is playing on the computer and its transport buttons, as the system
/// shows them when the volume changes. Nothing is read until
/// <see cref="Start"/>. <see cref="Changed"/> can come from any thread.
/// </summary>
public interface INowPlaying
{
    event EventHandler? Changed;

    /// <summary>Starts listening; a second call changes nothing.</summary>
    void Start();

    void Stop();

    /// <summary>Null when nothing is playing.</summary>
    PlayingTrack? Track { get; }

    /// <summary>Worked out at the moment of the call; null when nothing is playing.</summary>
    PlayingProgress? Progress();

    Task PreviousAsync();

    Task PlayPauseAsync();

    Task NextAsync();

    void ChangeVolume(ComputerVolume change);
}
