using EcclesiaCast.Presentation.Strings;
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>One line of a list of the countdown tab: what it says and what it means.</summary>
public sealed record CountdownOption<T>(string Text, T Value)
{
    public override string ToString() => Text;
}

/// <summary>
/// The «Cuenta» tab of the tools at the bottom right: starts a countdown with
/// one click and offers what is changed most. The rest (fonts, colours,
/// choosing a video or a background) stays in the countdown window; both
/// remember the same settings.
/// </summary>
public sealed partial class MainViewModel
{
    [ObservableProperty]
    private string _panelCountdownMinutes = "5";

    [ObservableProperty]
    private string _panelCountdownClock = "10:30";

    [ObservableProperty]
    private string _panelCountdownHeading = string.Empty;

    [ObservableProperty]
    private string _panelCountdownFinished = string.Empty;

    [ObservableProperty]
    private CountdownOption<CountdownPlace>? _panelCountdownPlace;

    [ObservableProperty]
    private CountdownOption<CountdownStyle>? _panelCountdownStyle;

    [ObservableProperty]
    private CountdownOption<CountdownBackdrop>? _panelCountdownBackdrop;

    [ObservableProperty]
    private CountdownOption<CountdownEndAction>? _panelCountdownEnd;

    public ObservableCollection<CountdownOption<CountdownPlace>> PanelCountdownPlaces { get; } = [];

    public ObservableCollection<CountdownOption<CountdownStyle>> PanelCountdownStyles { get; } = [];

    public ObservableCollection<CountdownOption<CountdownBackdrop>> PanelCountdownBackdrops { get; } = [];

    public ObservableCollection<CountdownOption<CountdownEndAction>> PanelCountdownEnds { get; } = [];

    /// <summary>Fills the tab with what was chosen last time; called each time it is opened.</summary>
    public void LoadCountdownPanel()
    {
        var saved = LoadCountdownSettings();

        PanelCountdownMinutes = saved.Minutes.ToString(CultureInfo.InvariantCulture);
        PanelCountdownClock = saved.Clock;
        PanelCountdownHeading = saved.Heading;
        PanelCountdownFinished = saved.FinishedMessage;

        PanelCountdownPlace = Fill(PanelCountdownPlaces,
            new[] { CountdownPlace.Screen, CountdownPlace.Both, CountdownPlace.Stream }
                .Select(p => new CountdownOption<CountdownPlace>(PlaceText(p), p)),
            saved.Place);

        var styles = CountdownStyle.Presets.Select(s => new CountdownOption<CountdownStyle>(FactoryNames.Name(FactoryKind.Countdown, s.Name), s)).ToList();
        // One that was touched up in the window is offered as it is.
        if (styles.All(s => s.Value != saved.Style))
            styles.Insert(0, new(string.Format(Textos.Cuenta_Panel_ATuGusto, FactoryNames.Name(FactoryKind.Countdown, saved.Style.Name)), saved.Style));
        PanelCountdownStyle = Fill(PanelCountdownStyles, styles, saved.Style);

        var backdrops = new List<CountdownOption<CountdownBackdrop>>
        {
            new(Textos.Cuenta_Panel_FondoPuesto, CountdownBackdrop.Current),
            new(Textos.Cuenta_Panel_ElLogo, CountdownBackdrop.Logo),
        };
        if (saved.BackdropMedia is { } backdrop)
            backdrops.Add(new(backdrop.Name, CountdownBackdrop.Library));
        PanelCountdownBackdrop = Fill(PanelCountdownBackdrops, backdrops, saved.Backdrop);

        var ends = new List<CountdownOption<CountdownEndAction>>
        {
            new(CoreTexts.CountdownEndName(CountdownEndAction.Nothing), CountdownEndAction.Nothing),
            new(CoreTexts.CountdownEndName(CountdownEndAction.Logo), CountdownEndAction.Logo),
            new(CoreTexts.CountdownEndName(CountdownEndAction.Black), CountdownEndAction.Black),
        };
        if (saved.EndAction.NeedsMedia() && saved.EndMedia is { } endMedia)
            ends.Add(new($"{CoreTexts.CountdownEndName(saved.EndAction)}: {endMedia.Name}", saved.EndAction));
        PanelCountdownEnd = Fill(PanelCountdownEnds, ends, saved.EndAction);
    }

    private static CountdownOption<T> Fill<T>(
        ObservableCollection<CountdownOption<T>> list, IEnumerable<CountdownOption<T>> options, T chosen)
    {
        list.Clear();
        foreach (var option in options)
            list.Add(option);

        return list.FirstOrDefault(o => EqualityComparer<T>.Default.Equals(o.Value, chosen)) ?? list[0];
    }

    /// <summary>The quick buttons («5 min») and «▶» of the minutes box.</summary>
    [RelayCommand]
    private void StartPanelCountdown(string? minutes)
    {
        var text = string.IsNullOrWhiteSpace(minutes) ? PanelCountdownMinutes : minutes;
        if (!int.TryParse(text.Trim(), out var amount) || amount <= 0)
        {
            StatusText = Textos.Cuenta_Panel_FaltanMinutos;
            return;
        }

        PanelCountdownMinutes = amount.ToString(CultureInfo.InvariantCulture);
        StartFromPanel((heading, finished) => Countdown.ForMinutes(amount, DateTimeOffset.Now, heading, finished));
    }

    /// <summary>«▶» of the clock box: counts down to that time.</summary>
    [RelayCommand]
    private void StartPanelCountdownAtClock()
    {
        if (!TimeOnly.TryParse(PanelCountdownClock.Trim(), CultureInfo.CurrentCulture, out var clock))
        {
            StatusText = Textos.Cuenta_Panel_FaltaHora;
            return;
        }

        StartFromPanel((heading, finished) => Countdown.UntilClock(clock, DateTimeOffset.Now, heading, finished));
    }

    private void StartFromPanel(Func<string, string, Countdown> create)
    {
        var saved = LoadCountdownSettings();
        var heading = PanelCountdownHeading.Trim();
        var finished = PanelCountdownFinished.Trim();
        var place = PanelCountdownPlace?.Value ?? saved.Place;
        var style = PanelCountdownStyle?.Value ?? saved.Style;
        var end = PanelCountdownEnd?.Value ?? saved.EndAction;

        var settings = saved with
        {
            Minutes = int.TryParse(PanelCountdownMinutes.Trim(), out var minutes) && minutes > 0 ? minutes : saved.Minutes,
            Clock = PanelCountdownClock.Trim(),
            Heading = heading,
            FinishedMessage = finished,
            Place = place,
            Style = style,
            Backdrop = PanelCountdownBackdrop?.Value ?? saved.Backdrop,
            EndAction = end,
            EndMedia = end.NeedsMedia() ? saved.EndMedia : null,
        };

        // As the window does: the place sets the «📡 Sale en la transmisión» box.
        StreamCountdown = place.OnStream();

        var countdown = create(heading, finished) with { Style = style, OnScreen = place.OnScreen() };
        ApplyCountdownChoice(new CountdownChoice(countdown, settings, Stop: false), _presentation.Countdown);
    }
}
