using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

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
        IFontCatalog? fonts = null,
        IReadOnlyList<(string Tab, bool TabOnTop, IReadOnlyList<(MediaItem Media, bool OnTop)> Items)>? backgrounds = null)
    {
        _now = now ?? (() => DateTimeOffset.Now);
        _opened = settings;
        _colorPicker = colorPicker;
        _backgrounds = backgrounds ?? [];
        _place = settings.Place;
        _backdropMedia = settings.BackdropMedia;
        // «Uno de la biblioteca» only counts with the picture still there.
        _backdrop = settings.Backdrop == CountdownBackdrop.Library && settings.BackdropMedia is null
            ? CountdownBackdrop.Current
            : settings.Backdrop;
        _streamBackdrop = settings.StreamBackdrop;
        _endAction = settings.EndAction;
        _endMedia = settings.EndMedia;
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

    // ── Dónde sale ───────────────────────────────────────────────

    /// <summary>The main screen, the stream (OBS / vMix) or both.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlaceBoth), nameof(PlaceScreen), nameof(PlaceStream))]
    private CountdownPlace _place;

    public bool PlaceBoth
    {
        get => Place == CountdownPlace.Both;
        set
        {
            if (value)
                Place = CountdownPlace.Both;
        }
    }

    public bool PlaceScreen
    {
        get => Place == CountdownPlace.Screen;
        set
        {
            if (value)
                Place = CountdownPlace.Screen;
        }
    }

    public bool PlaceStream
    {
        get => Place == CountdownPlace.Stream;
        set
        {
            if (value)
                Place = CountdownPlace.Stream;
        }
    }

    // ── Fondo ────────────────────────────────────────────────────

    /// <summary>What shows behind it on the main screen: what is on, the logo, or one of the library.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BackdropCurrent), nameof(BackdropLogo), nameof(BackdropLibrary), nameof(BackdropNote))]
    private CountdownBackdrop _backdrop;

    /// <summary>The picture or video of the library, for <see cref="CountdownBackdrop.Library"/>.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BackdropText))]
    private MediaItem? _backdropMedia;

    /// <summary>True when the stream gets the background too; false leaves it transparent over the camera.</summary>
    [ObservableProperty]
    private bool _streamBackdrop;

    public bool BackdropCurrent
    {
        get => Backdrop == CountdownBackdrop.Current;
        set
        {
            if (value)
                Backdrop = CountdownBackdrop.Current;
        }
    }

    public bool BackdropLogo
    {
        get => Backdrop == CountdownBackdrop.Logo;
        set
        {
            if (value)
                Backdrop = CountdownBackdrop.Logo;
        }
    }

    public bool BackdropLibrary
    {
        get => Backdrop == CountdownBackdrop.Library;
        set
        {
            if (value)
                Backdrop = CountdownBackdrop.Library;
        }
    }

    /// <summary>The text of the third choice: the name of the one chosen, once there is one.</summary>
    public string BackdropText => BackdropMedia is null
        ? Textos.Cuenta_Ventana_Fondo_Biblioteca
        : string.Format(Textos.Cuenta_Ventana_Fondo_DeLaBiblioteca, BackdropMedia.Name);

    /// <summary>What the corner of the preview says when the background cannot be drawn there.</summary>
    public string BackdropNote => Backdrop switch
    {
        CountdownBackdrop.Logo => Textos.Cuenta_Ventana_Fondo_NotaLogo,
        CountdownBackdrop.Library => string.Empty,
        _ => Textos.Cuenta_Ventana_Fondo_NotaPuesto,
    };

    /// <summary>The box of the stream's background only means something when it goes to the stream.</summary>
    public bool StreamBackdropEnabled => Place != CountdownPlace.Screen;

    /// <summary>Raised when «Uno de la biblioteca» is chosen and there is none yet: the window opens the list.</summary>
    public event EventHandler? ChooseBackdropRequested;

    partial void OnBackdropChanged(CountdownBackdrop value)
    {
        if (value == CountdownBackdrop.Library && BackdropMedia is null)
            ChooseBackdropRequested?.Invoke(this, EventArgs.Empty);
    }

    partial void OnPlaceChanged(CountdownPlace value) => OnPropertyChanged(nameof(StreamBackdropEnabled));

    /// <summary>«Elegir…» of the background: the whole library by folder; the row clicked is the background.</summary>
    public IReadOnlyList<MenuRow> BackdropMenu() =>
        MediaMenu(_ => true, media =>
        {
            BackdropMedia = media;
            Backdrop = CountdownBackdrop.Library;
        });

    /// <summary>
    /// The menu closed without picking: «Uno de la biblioteca» with none chosen
    /// goes back to the background that is on the screen.
    /// </summary>
    public void BackdropMenuClosed()
    {
        if (!_picked && BackdropMedia is null && Backdrop == CountdownBackdrop.Library)
            Backdrop = CountdownBackdrop.Current;
    }

    // ── Al llegar a cero ─────────────────────────────────────────

    /// <summary>Every action at zero, with the name the operator reads.</summary>
    public static IReadOnlyList<CountdownEndChoice> EndChoices { get; } =
        [.. Enum.GetValues<CountdownEndAction>().Select(a => new CountdownEndChoice(a, CountdownEnd.Name(a)))];

    /// <summary>What happens when it reaches zero.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedEnd), nameof(NeedsEndMedia), nameof(EndMediaText))]
    private CountdownEndAction _endAction;

    /// <summary>The picture or video of the library for the actions that need one.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EndMediaText))]
    private MediaItem? _endMedia;

    /// <summary>The list's selection; a line picked there sets <see cref="EndAction"/>.</summary>
    public CountdownEndChoice SelectedEnd
    {
        get => EndChoices.First(c => c.Action == EndAction);
        set
        {
            if (value is not null)
                EndAction = value.Action;
        }
    }

    /// <summary>True when «Elegir…» has something to choose.</summary>
    public bool NeedsEndMedia => EndAction.NeedsMedia();

    /// <summary>What will happen, in a sentence, and what is still missing to make it happen.</summary>
    public string EndMediaText => EndAction switch
    {
        CountdownEndAction.Nothing => Textos.Cuenta_Ventana_Cero_Nada,
        CountdownEndAction.Logo => Textos.Cuenta_Ventana_Cero_Logo,
        CountdownEndAction.Black => Textos.Cuenta_Ventana_Cero_Negro,
        _ when EndMedia is null => Textos.Cuenta_Ventana_Cero_FaltaElegir,
        CountdownEndAction.Background => string.Format(Textos.Cuenta_Ventana_Cero_Fondo, EndMedia.Name),
        _ => string.Format(Textos.Cuenta_Ventana_Cero_PantallaCompleta, EndMedia.Name),
    };

    /// <summary>Raised when the action chosen needs a picture or video and there is none: the window opens the list.</summary>
    public event EventHandler? ChooseEndRequested;

    partial void OnEndActionChanged(CountdownEndAction value)
    {
        // A picture chosen for the background does not do as a video.
        if (value == CountdownEndAction.Video && EndMedia is { Type: not MediaType.Video })
            EndMedia = null;

        // «Poner un video» without one chosen yet opens the list, like the library background does.
        if (value.NeedsMedia() && EndMedia is null)
            ChooseEndRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>«Elegir…» of the end: the library by folder, only what the action can show.</summary>
    public IReadOnlyList<MenuRow> EndMenu()
    {
        var action = EndAction;
        return MediaMenu(
            media => action == CountdownEndAction.Video ? media.Type == MediaType.Video : media.Type is MediaType.Image or MediaType.Video,
            media => EndMedia = media);
    }

    /// <summary>The menu closed without picking: the sentence says again what is still missing.</summary>
    public void EndMenuClosed()
    {
        if (!_picked)
            OnPropertyChanged(nameof(EndMediaText));
    }

    private readonly IReadOnlyList<(string Tab, bool TabOnTop, IReadOnlyList<(MediaItem Media, bool OnTop)> Items)> _backgrounds;

    private bool _picked;

    /// <summary>The library by folder, only the media that pass <paramref name="accepts"/>; each row picks one.</summary>
    private IReadOnlyList<MenuRow> MediaMenu(Func<MediaItem, bool> accepts, Action<MediaItem> picked)
    {
        _picked = false;
        var tabs = new List<MenuRow>();
        foreach (var (tab, tabOnTop, allItems) in _backgrounds)
        {
            var items = allItems.Where(i => accepts(i.Media)).Take(LibraryMenus.BackgroundsPerTab).ToList();
            if (items.Count == 0)
                continue;

            tabs.Add(new MenuRow(MenuRowKind.Item, string.IsNullOrWhiteSpace(tab) ? Textos.Cuenta_Ventana_SinCarpeta : tab,
                OnTop: tabOnTop, IsName: true,
                Rows: [.. items.Select(item => new MenuRow(MenuRowKind.Item, item.Media.Name,
                    Click: () =>
                    {
                        _picked = true;
                        picked(item.Media);
                    },
                    OnTop: item.OnTop && !tabOnTop, IsName: true, Media: item.Media))]));
        }

        return tabs.Count == 0
            ? [new MenuRow(MenuRowKind.Item, Textos.Cuenta_Ventana_NadaDeEsteTipo, IsEnabled: false)]
            : tabs;
    }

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

        countdown = countdown with { Style = Style.Normalized(), OnScreen = Place.OnScreen() };
        Choice = new CountdownChoice(countdown, Remembered(heading, finished), Stop: false);
        return true;
    }

    /// <summary>
    /// «Cambiar sin reiniciar»: the one that runs takes the words, the style, the
    /// background and the place written here, and keeps its time. Nothing about
    /// the time is read, so it never fails; only the words travel.
    /// </summary>
    public void Keep()
    {
        var heading = (Heading ?? "").Trim();
        var finished = (FinishedMessage ?? "").Trim();
        var countdown = new Countdown(_now(), heading, finished) { Style = Style.Normalized(), OnScreen = Place.OnScreen() };
        Choice = new CountdownChoice(countdown, Remembered(heading, finished), Stop: false, KeepTime: true);
    }

    /// <summary>What to remember for next Sunday: everything this window asks, as WPF's does.</summary>
    private CountdownSettings Remembered(string heading, string finished) => _opened with
    {
        Style = Style.Normalized(),
        Place = Place,
        Backdrop = Backdrop == CountdownBackdrop.Library && BackdropMedia is null ? CountdownBackdrop.Current : Backdrop,
        BackdropMedia = BackdropMedia,
        StreamBackdrop = StreamBackdrop,
        EndAction = EndAction,
        EndMedia = EndMedia,
        Minutes = int.TryParse((Minutes ?? "").Trim(), out var saved) && saved > 0 ? saved : 5,
        Clock = (Clock ?? "").Trim(),
        Heading = heading,
        FinishedMessage = finished,
    };

    /// <summary>«Detener la que corre».</summary>
    public void Stop() => Choice = new CountdownChoice(null, CountdownSettings.Default, Stop: true);

    private bool Fail(string message)
    {
        Error = message;
        return false;
    }
}

/// <summary>One line of the list «Y además, al llegar a cero».</summary>
public sealed record CountdownEndChoice(CountdownEndAction Action, string Text);
