using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// Sets up the "we start in 5:00" screen. Two ways to say when, because both
/// come up: a stretch of minutes when the band finishes the sound check, and
/// a time on the clock when the service has a fixed start.
/// </summary>
public sealed partial class CountdownViewModel : ObservableObject
{
    private readonly Func<DateTimeOffset> _now;

    private readonly IColorPicker? _colorPicker;

    public CountdownViewModel(
        CountdownSettings settings,
        bool isRunning,
        Func<DateTimeOffset>? now = null,
        IColorPicker? colorPicker = null,
        IFontCatalog? fonts = null)
    {
        _now = now ?? (() => DateTimeOffset.Now);
        _opened = settings;
        _colorPicker = colorPicker;
        FontNames = fonts?.InstalledFamilies() ?? [];
        _style = settings.Style.Normalized();
        IsRunning = isRunning;
        _minutes = settings.Minutes.ToString(CultureInfo.InvariantCulture);
        _clock = settings.Clock;
        _heading = settings.Heading;
        _finishedMessage = settings.FinishedMessage;
    }

    private readonly CountdownSettings _opened;

    /// <summary>One is already on screen: there is something to stop.</summary>
    public bool IsRunning { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ByClock))]
    private bool _byMinutes = true;

    /// <summary>The other way of saying when.</summary>
    public bool ByClock
    {
        get => !ByMinutes;
        set
        {
            if (value)
                ByMinutes = false;
        }
    }

    [ObservableProperty]
    private string _minutes;

    [ObservableProperty]
    private string _clock;

    [ObservableProperty]
    private string _heading;

    [ObservableProperty]
    private string _finishedMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _error;

    public bool HasError => Error is not null;

    // ── Estilo ───────────────────────────────────────────────────

    /// <summary>How it looks: a ready style, touched up or not.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HeadingFont), nameof(ClockFont), nameof(HeadingColor), nameof(ClockColor))]
    [NotifyPropertyChangedFor(nameof(PreviewCountdown))]
    private CountdownStyle _style;

    /// <summary>The fonts of the computer, for the two lists of typefaces.</summary>
    public IReadOnlyList<string> FontNames { get; }

    /// <summary>The styles that come with the program, one small picture each.</summary>
    public IReadOnlyList<CountdownStyle> Presets => CountdownStyle.Presets;

    /// <summary>A click on a ready style puts it, replacing what was touched up.</summary>
    public void UseStyle(CountdownStyle preset) => Style = preset.Normalized();

    /// <summary>The typeface of the line on top; a blank name is left as it was.</summary>
    public string HeadingFont
    {
        get => Style.HeadingFont;
        set
        {
            if (!string.IsNullOrWhiteSpace(value) && value.Trim() != Style.HeadingFont)
                Style = Style with { HeadingFont = value.Trim() };
        }
    }

    /// <summary>The typeface of the number; a blank name is left as it was.</summary>
    public string ClockFont
    {
        get => Style.ClockFont;
        set
        {
            if (!string.IsNullOrWhiteSpace(value) && value.Trim() != Style.ClockFont)
                Style = Style with { ClockFont = value.Trim() };
        }
    }

    public string HeadingColor => Style.HeadingColor;

    public string ClockColor => Style.ClockColor;

    /// <summary>«Color del texto de arriba»: the colour window; nothing changes when it is closed.</summary>
    public void PickHeadingColor()
    {
        if (_colorPicker?.Pick(Style.HeadingColor) is { } picked && picked != _colorPicker.Transparent)
            Style = Style with { HeadingColor = picked };
    }

    /// <summary>«Color del número».</summary>
    public void PickClockColor()
    {
        if (_colorPicker?.Pick(Style.ClockColor) is { } picked && picked != _colorPicker.Transparent)
            Style = Style with { ClockColor = picked };
    }

    /// <summary>
    /// What the preview shows: five minutes, frozen, with the words as they are
    /// typed and the style as it is now, drawn by the same screen that draws it.
    /// </summary>
    public Countdown PreviewCountdown => new(DateTimeOffset.UnixEpoch, (Heading ?? string.Empty).Trim(), string.Empty)
    {
        Style = Style,
        PausedLeft = TimeSpan.FromMinutes(5),
    };

    partial void OnHeadingChanged(string value) => OnPropertyChanged(nameof(PreviewCountdown));

    /// <summary>What the operator decided; null while they have not.</summary>
    public CountdownChoice? Choice { get; private set; }

    /// <summary>What the box of the minutes takes while typing.</summary>
    public static bool IsDigits(string text) => text.All(char.IsDigit);

    /// <summary>One of the usual stretches: «5», «10»…</summary>
    public void UsePreset(string minutes)
    {
        Minutes = minutes;
        ByMinutes = true;
    }

    /// <summary>
    /// «Proyectar»: true when the countdown can run (<see cref="Choice"/>),
    /// false when what was written does not read and <see cref="Error"/> says so.
    /// </summary>
    public bool Start()
    {
        var heading = (Heading ?? "").Trim();
        var finished = (FinishedMessage ?? "").Trim();
        var clockText = (Clock ?? "").Trim();
        var minutesText = (Minutes ?? "").Trim();
        var now = _now();

        Countdown countdown;
        if (ByClock)
        {
            if (!TimeOnly.TryParse(clockText, CultureInfo.CurrentCulture, out var clock))
                return Fail("Escribí la hora como 10:30 o 19:00.");

            countdown = Countdown.UntilClock(clock, now, heading, finished);
        }
        else
        {
            if (!int.TryParse(minutesText, out var minutes) || minutes <= 0)
                return Fail("Poné cuántos minutos faltan, por ejemplo 5.");

            countdown = Countdown.ForMinutes(minutes, now, heading, finished);
        }

        // What to remember for next Sunday. What this window does not ask (the
        // place, the style, the end of 1.6.x) stays as it was chosen in the tab
        // «Cuenta regresiva» or in Windows, and this countdown follows it too.
        var style = Style.Normalized();
        countdown = countdown with { Style = style, OnScreen = _opened.Place.OnScreen() };
        var settings = _opened with
        {
            Style = style,
            Minutes = int.TryParse(minutesText, out var saved) && saved > 0 ? saved : 5,
            Clock = clockText,
            Heading = heading,
            FinishedMessage = finished,
        };
        Choice = new CountdownChoice(countdown, settings, Stop: false);
        return true;
    }

    /// <summary>«Detener la que corre».</summary>
    public void Stop() => Choice = new CountdownChoice(null, CountdownSettings.Default, Stop: true);

    private bool Fail(string message)
    {
        Error = message;
        return false;
    }
}
