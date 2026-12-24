namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// The single source of truth for what is live on the projection output.
/// The operator UI drives it; output surfaces (projector window, previews,
/// and later stage display or NDI) only listen to <see cref="Changed"/>.
/// </summary>
public interface IPresentationService
{
    SlideContent? CurrentSlide { get; }

    OutputState State { get; }

    /// <summary>
    /// Bottom-of-screen announcement (lower third) shown above everything
    /// else, independent of the output state. Null when hidden.
    /// </summary>
    string? OverlayMessage { get; }

    /// <summary>
    /// What is marked inside the projected text (like a marker pen over the
    /// live verse): terms typed in the Resaltar box, which mark every
    /// appearance, and single appearances pointed at on the Live panel.
    /// Empty when nothing is marked.
    /// </summary>
    HighlightSet Highlight { get; }

    /// <summary>
    /// What shows behind the background where it does not reach — another
    /// library item, resolved from the background's fill setting. Null means
    /// the flat fill colour.
    /// </summary>
    Media.MediaItem? BackgroundFill { get; }

    /// <summary>
    /// Background layer behind the text (image or looping video), independent
    /// of the slide and its theme. Null shows the plain background. Persists
    /// across slide changes, like ProPresenter's backgrounds.
    /// </summary>
    Media.MediaItem? Background { get; }

    /// <summary>
    /// The logo shown in <see cref="OutputState.Logo"/>. Churches keep one per
    /// kind of meeting, so the operator switches it instead of editing it.
    /// Null falls back to the app's built-in wordmark.
    /// </summary>
    Logos.Logo? ActiveLogo { get; }

    /// <summary>
    /// The "we start in 5:00" screen, counting down over the background.
    /// Null when there is none running.
    /// </summary>
    Countdown? Countdown { get; }

    /// <summary>
    /// Notes only the stage display shows — an outline for whoever is
    /// preaching, or a reminder for the band. Never reaches the congregation.
    /// </summary>
    string? StageNotes { get; }

    /// <summary>Raised whenever the slide, the output state or the overlay changes.</summary>
    event EventHandler? Changed;

    /// <summary>Chooses which logo the Logo state shows.</summary>
    void SetActiveLogo(Logos.Logo? logo);

    /// <summary>Puts a slide live and switches the output to content; a different slide drops every mark.</summary>
    void GoLive(SlideContent slide);

    /// <summary>
    /// Replaces the live slide with the same words drawn another way (the
    /// A− / A+ of the live verse), keeping the marks and the output state:
    /// with Black on, the new size is waiting under it. Nothing happens
    /// without a live slide.
    /// </summary>
    void Redraw(SlideContent slide);

    /// <summary>
    /// Forgets the live slide and its marks and leaves the output on
    /// background-only. A page of a presentation is a picture, not a slide:
    /// the words shown before it must not come back when Clear is toggled.
    /// </summary>
    void ClearText();

    /// <summary>Toggles between background-only and the current content.</summary>
    void ToggleClear();

    /// <summary>Toggles between full black and the current content.</summary>
    void ToggleBlack();

    /// <summary>Toggles between the logo and the current content.</summary>
    void ToggleLogo();

    /// <summary>
    /// Puts the output in <paramref name="state"/> without toggling: used when
    /// the output was off, so the key that turns it on shows what it names.
    /// </summary>
    void ShowState(OutputState state);

    /// <summary>Shows an announcement at the bottom of the output.</summary>
    void ShowOverlay(string message);

    void HideOverlay();

    /// <summary>The name plate on the screen (a «lower third»), or null.</summary>
    NamePlate? NamePlate { get; }

    /// <summary>Shows who is speaking at the bottom left, over everything.</summary>
    void ShowNamePlate(NamePlate plate);

    void HideNamePlate();

    /// <summary>Sets what is marked in the projected text; <see cref="HighlightSet.None"/> clears it.</summary>
    void SetHighlight(HighlightSet highlight);

    /// <summary>
    /// Sets the background layer; null clears it. <paramref name="fill"/> is
    /// the item that shows behind it, already looked up by the caller.
    /// </summary>
    void SetBackground(Media.MediaItem? background, Media.MediaItem? fill = null);

    /// <summary>
    /// Shows the new settings of the background that is already on screen
    /// (its scale, framing, colour…) without starting it over. Does nothing
    /// when <paramref name="background"/> is not the one on screen.
    /// </summary>
    void RefreshBackground(Media.MediaItem background, Media.MediaItem? fill = null);

    /// <summary>Hides the text so only the background shows (for image/video-only slides).</summary>
    void ShowBackgroundOnly();

    /// <summary>Sets the notes the stage display shows; null or blank clears them.</summary>
    void SetStageNotes(string? notes);

    /// <summary>Puts a countdown on the output, replacing any earlier one.</summary>
    void StartCountdown(Countdown countdown);

    /// <summary>
    /// Says whether the output is on and whether the stream carries the
    /// countdown. A countdown that is on neither screen nor stream stops until
    /// it is live again (one that counts to a clock time does not).
    /// </summary>
    void SetCountdownOutputs(bool outputOn, bool streamsCountdown);

    /// <summary>Takes the countdown off the output.</summary>
    void StopCountdown();
}
