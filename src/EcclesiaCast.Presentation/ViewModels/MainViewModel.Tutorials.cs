using EcclesiaCast.Core.Ui;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// The tutorials of Ayuda: which there are, their steps on this system and
/// what they need from here to open the phone and OBS windows beside their
/// cards. The windows themselves are made by each interface.
/// </summary>
public sealed partial class MainViewModel
{
    /// <summary>The tutorials that ship with the program plus any <c>.txt</c> in «Tutoriales» inside the data folder.</summary>
    public IReadOnlyList<Tutorial> LoadTutorials() =>
        TutorialFile.LoadAll(Path.Combine(_paths.DataFolder, "Tutoriales"), UiLanguage.Current);

    /// <summary>The welcome tour as this system reads it (see <see cref="TourParts.ForSystem"/>).</summary>
    public IReadOnlyList<TourStep> WelcomeStepsHere() => TourParts.ForSystem([.. WelcomeTour.Steps.Select(CoreTexts.WelcomeStep)], _platformInfo.System);

    /// <summary>The title and summary of a tutorial for its row in Ayuda.</summary>
    public (string Title, string Summary) CardOfTutorial(Tutorial tutorial) => TourParts.CardOf(tutorial, _platformInfo.System);

    /// <summary>The steps of a tutorial there are on this system (see <see cref="TourParts.StepsHere"/>).</summary>
    public IReadOnlyList<TourStep> StepsOfTutorial(Tutorial tutorial)
    {
        ArgumentNullException.ThrowIfNull(tutorial);
        return TourParts.StepsHere(tutorial.Steps, _platformInfo);
    }

    /// <summary>The local server, turned on if it was off; null when it could not start.</summary>
    public RemoteControlServer? RemoteForTutorial() => StartRemote() ? _remote : null;

    /// <summary>Keeps the phone's new PIN.</summary>
    public void KeepRemotePin(string pin) => _settings.Set(RemotePinKey, pin);

    /// <summary>Keeps OBS and vMix's new PIN.</summary>
    public void KeepObsPin(string pin) => _settings.Set(RemoteObsPinKey, pin);
}
