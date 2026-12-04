using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Presentation.Services;
using Serilog;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// What opens by itself once the operator's window is on screen, in the
/// order of App.xaml.cs of WPF: «Acerca de» the very first time, then the
/// Bible package chosen when installing, then (the first time) the welcome
/// tour, then the question about a run that ended badly.
/// </summary>
public static class StartupNotices
{
    public static async Task ShowAsync(
        ISettingsStore settings, Action showFirstAbout, Func<Task> offerBiblePackage, Action startTour,
        Action askAfterCrash)
    {
        // Once, the first time the program ever opens.
        var firstRun = OneTimeNotice.ShouldShow(settings, AppInfo.AboutSeenKey);
        if (firstRun)
            showFirstAbout();

        var biblePackage = offerBiblePackage();

        // The first time, after those two, the tour of the window. Someone
        // updating from an older version already saw «Acerca de», so it does
        // not open by itself for them (it is in Ayuda).
        if (firstRun)
        {
            try
            {
                await biblePackage;
                startTour();
            }
            catch (Exception ex)
            {
                // A tour that cannot be drawn must not stand in the way.
                Log.Warning(ex, "The welcome tour could not start");
            }
        }

        askAfterCrash();
    }
}
