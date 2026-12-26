using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Presentation.Services;

/// <summary>What the operator chose last time, so they do not choose it again.</summary>
public sealed record CountdownSettings(int Minutes, string Clock, string Heading, string FinishedMessage)
{
    public static readonly CountdownSettings Default = new(5, "10:30", "Empezamos en", "¡Bienvenidos!"); // no se traduce: se proyecta

    /// <summary>The main screen, the stream (OBS / vMix) or both.</summary>
    public CountdownPlace Place { get; init; } = CountdownPlace.Screen;

    /// <summary>What shows behind it on the main screen.</summary>
    public CountdownBackdrop Backdrop { get; init; } = CountdownBackdrop.Current;

    /// <summary>The picture or video of the library, when <see cref="Backdrop"/> is <see cref="CountdownBackdrop.Library"/>.</summary>
    public MediaItem? BackdropMedia { get; init; }

    /// <summary>True when the stream gets the background too; false leaves it transparent over the camera.</summary>
    public bool StreamBackdrop { get; init; }

    public CountdownStyle Style { get; init; } = CountdownStyle.Classic;

    /// <summary>What happens when it reaches zero. Remembered, like everything else here.</summary>
    public CountdownEndAction EndAction { get; init; } = CountdownEndAction.Nothing;

    /// <summary>The picture or video of the library for the video, background and announcement actions.</summary>
    public MediaItem? EndMedia { get; init; }
}

/// <summary>
/// What the operator decided in the countdown window. <paramref name="KeepTime"/>
/// is «Cambiar sin reiniciar»: the running one takes the new look, texts and
/// place, and keeps its time.
/// </summary>
public sealed record CountdownChoice(Countdown? Countdown, CountdownSettings Settings, bool Stop, bool KeepTime = false);

/// <summary>Setting up the pre-service countdown.</summary>
public interface ICountdownDialog
{
    /// <summary>Returns null when the operator closed the window without deciding.</summary>
    /// <param name="backgrounds">The pictures and videos of the library, by folder, to choose a background from.</param>
    CountdownChoice? Show(
        CountdownSettings settings,
        bool isRunning,
        IReadOnlyList<(string Tab, bool TabOnTop, IReadOnlyList<(MediaItem Media, bool OnTop)> Items)> backgrounds);
}
