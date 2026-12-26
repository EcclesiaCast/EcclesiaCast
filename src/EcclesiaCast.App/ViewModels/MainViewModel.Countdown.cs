using System.Globalization;
using System.IO;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.App.Services;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using Serilog;

namespace EcclesiaCast.App.ViewModels;

/// <summary>
/// The pre-service countdown: the window that sets it up, where it goes (the
/// main screen, the stream or both), what shows behind it, and the little bar
/// at the bottom right of the program that pauses it, gives it more time and
/// stops it while it runs.
/// </summary>
public sealed partial class MainViewModel
{
    private const string CountdownScreenKey = "countdown.screen";
    private const string CountdownBackdropKey = "countdown.backdrop";
    private const string CountdownBackdropMediaKey = "countdown.backdropMedia";
    private const string CountdownStreamBackdropKey = "countdown.streamBackdrop";

    /// <summary>What goes behind the running countdown, as it was chosen when it started.</summary>
    private CountdownBackdrop _countdownBackdrop;

    private MediaItem? _countdownBackdropMedia;

    /// <summary>True when the stream gets the countdown's background too.</summary>
    private bool _countdownStreamBackdrop;

    private DispatcherTimer? _countdownBarTimer;

    /// <summary>What to do at zero, as it was chosen when the countdown started.</summary>
    private CountdownEndAction _countdownEndAction;

    private MediaItem? _countdownEndMedia;

    /// <summary>True once the action at zero has run, so it happens once per countdown (more time re-arms it).</summary>
    private bool _countdownEndRan;

    /// <summary>What is left, for the bar at the bottom right («4:59», or the closing words).</summary>
    [ObservableProperty]
    private string _countdownRemaining = string.Empty;

    [ObservableProperty]
    private bool _isCountdownPaused;

    /// <summary>Stopped because it is not live: the output is off.</summary>
    [ObservableProperty]
    private bool _isCountdownHeld;

    /// <summary>Where it is going out, for the bar: «Pantalla y OBS», «Sólo pantalla», «Sólo OBS».</summary>
    [ObservableProperty]
    private string _countdownPlaceText = string.Empty;

    /// <summary>
    /// The screen that counts down to the start of the service. What the
    /// operator chose is remembered, because a church starts at the same time
    /// every Sunday and nobody should retype "Empezamos en" every week.
    /// </summary>
    [RelayCommand]
    private void OpenCountdown()
    {
        var saved = LoadCountdownSettings();
        var running = _presentation.Countdown;

        var choice = _countdownDialog.Show(saved, running is not null, BackgroundChoicesByTab());
        if (choice is null)
            return;

        if (choice.Stop)
        {
            StopCountdown();
            return;
        }

        ApplyCountdownChoice(choice, running);
        LoadCountdownPanel();
    }

    /// <summary>Remembers what was chosen and puts the countdown up: from its window or from its tab.</summary>
    private void ApplyCountdownChoice(CountdownChoice choice, Countdown? running)
    {
        SaveCountdownSettings(choice.Settings);

        // «📡 Sale en la transmisión» is the same box: the place sets it.
        StreamCountdown = choice.Settings.Place.OnStream();

        if (choice.Countdown is not { } chosen)
            return;

        var backdropChanged = running is null || !choice.KeepTime
            || choice.Settings.Backdrop != _countdownBackdrop
            || choice.Settings.BackdropMedia?.Id != _countdownBackdropMedia?.Id
            || chosen.OnScreen != running.OnScreen;

        _countdownBackdrop = choice.Settings.Backdrop;
        _countdownBackdropMedia = choice.Settings.BackdropMedia;
        _countdownStreamBackdrop = choice.Settings.StreamBackdrop;
        _countdownEndAction = choice.Settings.EndAction;
        _countdownEndMedia = choice.Settings.EndMedia;
        // A countdown that is only being changed and had already run its action does not run it twice.
        if (!choice.KeepTime || running is null)
            _countdownEndRan = false;

        var countdown = choice.KeepTime && running is not null
            ? running with
            {
                Heading = chosen.Heading,
                FinishedMessage = chosen.FinishedMessage,
                Style = chosen.Style,
                OnScreen = chosen.OnScreen,
            }
            : chosen;

        if (countdown.OnScreen && backdropChanged)
            PutCountdownBackdrop(choice.Settings);

        // The countdown takes the words off: they stop counting as «live».
        if (countdown.OnScreen && _presentation.CurrentSlide is not null)
        {
            _liveSlideOrigin = SlideOrigin.None;
            _textLiveTitle = null;
        }

        SyncCountdownOutputs();
        _presentation.StartCountdown(countdown);
        // On an output the test pattern turned on: it stays.
        _patternOutput.CountdownTouched(countdown.OnScreen, StreamCountdown);
        StatusText = choice.KeepTime
            ? "Cuenta regresiva cambiada; sigue con su tiempo."
            : $"Cuenta regresiva: {countdown.Format(DateTimeOffset.Now)} ({PlaceText(choice.Settings.Place).ToLowerInvariant()}).";
        if (_presentation.Countdown?.IsHeld == true)
            StatusText += " Empieza a correr cuando prendas la salida.";
    }

    /// <summary>
    /// On the main screen: the logo (as the Logo button shows it) or a picture
    /// or video of the library, put as any background is. «El que esté puesto»
    /// leaves the screen alone.
    /// </summary>
    private void PutCountdownBackdrop(CountdownSettings settings)
    {
        switch (settings.Backdrop)
        {
            case CountdownBackdrop.Logo when _presentation.State != OutputState.Logo:
                _presentation.ShowState(OutputState.Logo);
                break;
            case CountdownBackdrop.Library when settings.BackdropMedia is { } media:
                ApplyBackgroundCore(media);
                break;
        }
    }

    /// <summary>«⏸ / ▶» of the bar.</summary>
    [RelayCommand]
    private void ToggleCountdownPause()
    {
        if (_presentation.Countdown is not { } countdown)
            return;

        var now = DateTimeOffset.Now;
        if (countdown.IsPaused)
        {
            _presentation.StartCountdown(countdown.Resume(now));
            _patternOutput.CountdownTouched(countdown.OnScreen, StreamCountdown); // as when it starts
            StatusText = "Cuenta regresiva: sigue.";
        }
        else if (!countdown.HasFinished(now))
        {
            _presentation.StartCountdown(countdown.Pause(now));
            _patternOutput.CountdownTouched(countdown.OnScreen, StreamCountdown); // as the pause of a video
            StatusText = $"Cuenta regresiva en pausa en {countdown.Format(now)}.";
        }
    }

    /// <summary>«+10 s», «+30 s», «+1 min» (and «−10 s») of the bar: the seconds come as the parameter.</summary>
    [RelayCommand]
    private void AddCountdownTime(string? seconds)
    {
        if (_presentation.Countdown is not { } countdown
            || !int.TryParse(seconds, NumberStyles.Integer, CultureInfo.InvariantCulture, out var amount))
            return;

        var now = DateTimeOffset.Now;
        var changed = countdown.AddTime(TimeSpan.FromSeconds(amount), now);
        _presentation.StartCountdown(changed);
        _patternOutput.CountdownTouched(changed.OnScreen, StreamCountdown);
        StatusText = $"Cuenta regresiva: {changed.Format(now)}.";
    }

    [RelayCommand]
    private void StopCountdown()
    {
        if (_presentation.Countdown is null)
            return;

        _presentation.StopCountdown();
        StatusText = "Cuenta regresiva detenida.";
    }

    /// <summary>Tells the countdown whether it is live, so it only runs then.</summary>
    private void SyncCountdownOutputs() => _presentation.SetCountdownOutputs(IsProjecting, StreamCountdown);

    /// <summary>Keeps the bar's number moving while a countdown runs; called on every change of the output.</summary>
    private void UpdateCountdownBar()
    {
        var countdown = _presentation.Countdown;
        IsCountdownRunning = countdown is not null;
        IsCountdownPaused = countdown?.IsPaused == true;
        IsCountdownHeld = countdown is { IsHeld: true, IsPaused: false };
        CountdownPlaceText = countdown switch
        {
            null => string.Empty,
            { IsHeld: true, IsPaused: false } => "Detenida: sigue cuando la salida esté prendida y la cuenta salga en la pantalla o en la transmisión.",
            // «Sólo en la transmisión» and then the 📡 box unticked.
            { OnScreen: false } when !StreamCountdown =>
                "No sale en ningún lado: la casilla 📡 de la cuenta regresiva está destildada.",
            _ => PlaceText(CountdownPlaces.From(countdown.OnScreen, StreamCountdown)),
        };

        if (countdown is null)
        {
            _countdownBarTimer?.Stop();
            CountdownRemaining = string.Empty;
            return;
        }

        if (_countdownBarTimer is null)
        {
            _countdownBarTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _countdownBarTimer.Tick += (_, _) => TickCountdownBar();
        }

        _countdownBarTimer.Start();
        TickCountdownBar();
    }

    private void TickCountdownBar()
    {
        if (_presentation.Countdown is not { } countdown)
            return;

        var now = DateTimeOffset.Now;

        // Time was added after it reached zero: the action waits for the new zero.
        if (_countdownEndRan && !countdown.HasFinished(now))
            _countdownEndRan = false;

        if (CountdownEnd.ShouldFire(countdown, now, _countdownEndRan))
        {
            _countdownEndRan = true;
            var ran = false;
            _patternOutput.Happens(ScreenEvent.CountdownEnded, () => ran = RunCountdownEnd());
            if (ran)
                return;
        }

        CountdownRemaining = countdown.HasFinished(now) && !string.IsNullOrWhiteSpace(countdown.FinishedMessage)
            ? "0:00"
            : countdown.Format(now);
    }

    /// <summary>
    /// What the operator chose for the moment the countdown reaches zero. The
    /// countdown comes off first, or it would stay drawn over whatever goes up.
    /// False when there was nothing to do (the closing words stay).
    /// </summary>
    private bool RunCountdownEnd()
    {
        var action = CountdownEnd.Effective(_countdownEndAction, _countdownEndMedia is not null);
        if (action == CountdownEndAction.Nothing)
            return false;

        if (CountdownEnd.NeedsTheOutputOn(action, IsProjecting))
        {
            StatusText = $"La cuenta regresiva llegó a cero con la salida apagada: no se puso «{_countdownEndMedia!.Name}».";
            return false;
        }

        _presentation.StopCountdown();

        var media = _countdownEndMedia is { } chosen ? CurrentMedia(chosen) : null;
        switch (action)
        {
            case CountdownEndAction.Video or CountdownEndAction.Announcement when media is not null:
            {
                var onTop = media.Clone();
                onTop.Behavior = MediaBehavior.Foreground;
                ApplyBackgroundCore(onTop);
                break;
            }
            case CountdownEndAction.Background when media is not null:
            {
                var behind = media.Clone();
                behind.Behavior = MediaBehavior.Background;
                ApplyBackgroundCore(behind);
                break;
            }
            case CountdownEndAction.Logo:
                _presentation.ShowState(OutputState.Logo);
                break;
            case CountdownEndAction.Black:
                _presentation.ShowState(OutputState.Black);
                break;
        }

        Log.Information("La cuenta regresiva llegó a cero: {Action}", action);
        StatusText = $"Cuenta regresiva en cero: {CountdownEnd.Name(action).ToLowerInvariant()}.";
        return true;
    }

    partial void OnIsCountdownRunningChanged(bool value)
    {
        if (!value)
            _countdownBarTimer?.Stop();
    }

    private static string PlaceText(CountdownPlace place) => place switch
    {
        CountdownPlace.Both => "Pantalla y transmisión",
        CountdownPlace.Stream => "Sólo transmisión",
        _ => "Sólo pantalla",
    };

    private CountdownSettings LoadCountdownSettings()
    {
        var mediaId = int.TryParse(_settings.Get(CountdownBackdropMediaKey), out var id) ? id : 0;
        var media = mediaId > 0 ? _allMedia.FirstOrDefault(m => m.Id == mediaId) : null;
        var backdrop = Enum.TryParse<CountdownBackdrop>(_settings.Get(CountdownBackdropKey), out var b) ? b : CountdownBackdrop.Current;

        var endMediaId = int.TryParse(_settings.Get(CountdownEnd.MediaKey), out var endId) ? endId : 0;
        var endMedia = endMediaId > 0 ? _allMedia.FirstOrDefault(m => m.Id == endMediaId) : null;
        var endAction = CountdownEnd.Effective(CountdownEnd.Parse(_settings.Get(CountdownEnd.ActionKey)), endMedia is not null);

        return new CountdownSettings(
            int.TryParse(_settings.Get(CountdownMinutesKey), out var minutes) && minutes > 0
                ? minutes
                : CountdownSettings.Default.Minutes,
            _settings.Get(CountdownClockKey) ?? CountdownSettings.Default.Clock,
            _settings.Get(CountdownHeadingKey) ?? CountdownSettings.Default.Heading,
            _settings.Get(CountdownFinishedKey) ?? CountdownSettings.Default.FinishedMessage)
        {
            // Until the operator chooses, it is on the screen, and on the stream
            // only when the 📡 box says so (as before).
            Place = CountdownPlaces.From(_settings.Get(CountdownScreenKey) != "0", StreamCountdown),
            Backdrop = backdrop == CountdownBackdrop.Library && media is null ? CountdownBackdrop.Current : backdrop,
            BackdropMedia = media,
            StreamBackdrop = _settings.Get(CountdownStreamBackdropKey) == "1",
            Style = CountdownStyle.Parse(_settings.Get(CountdownStyle.SettingKey)),
            EndAction = endAction,
            EndMedia = endAction.NeedsMedia() ? endMedia : null,
        };
    }

    private void SaveCountdownSettings(CountdownSettings settings)
    {
        _settings.Set(CountdownMinutesKey, settings.Minutes.ToString(CultureInfo.InvariantCulture));
        _settings.Set(CountdownClockKey, settings.Clock);
        _settings.Set(CountdownHeadingKey, settings.Heading);
        _settings.Set(CountdownFinishedKey, settings.FinishedMessage);
        _settings.Set(CountdownScreenKey, settings.Place.OnScreen() ? "1" : "0");
        _settings.Set(CountdownBackdropKey, settings.Backdrop.ToString());
        _settings.Set(CountdownBackdropMediaKey, settings.BackdropMedia?.Id.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
        _settings.Set(CountdownStreamBackdropKey, settings.StreamBackdrop ? "1" : "0");
        _settings.Set(CountdownStyle.SettingKey, settings.Style.ToSetting());
        _settings.Set(CountdownEnd.ActionKey, settings.EndAction.ToString());
        _settings.Set(CountdownEnd.MediaKey, settings.EndMedia?.Id.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
    }

    /// <summary>
    /// The picture or video behind the countdown on the stream, when it is set to
    /// carry one: the one chosen from the library, the logo's file, or the
    /// background on the screen. Null when it goes transparent, or the file is
    /// not one a browser plays.
    /// </summary>
    private string? CountdownBackdropFile()
    {
        if (_presentation.Countdown is null || !_countdownStreamBackdrop || !StreamCountdown)
            return null;

        var path = _countdownBackdrop switch
        {
            CountdownBackdrop.Library => _countdownBackdropMedia?.Path,
            CountdownBackdrop.Logo => _presentation.ActiveLogo is { CanBeBackground: true } logo ? logo.Path : null,
            _ => _presentation.Background is { Type: MediaType.Image or MediaType.Video } background ? background.Path : null,
        };

        return !string.IsNullOrWhiteSpace(path)
               && StreamableExtensions.Contains(Path.GetExtension(path))
               && File.Exists(path)
            ? path
            : null;
    }
}
