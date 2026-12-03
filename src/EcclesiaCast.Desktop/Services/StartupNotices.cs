using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// What opens by itself once the operator's window is on screen, in the
/// order of App.xaml.cs of WPF: «Acerca de» the very first time, then the
/// Bible package chosen when installing, then the question about a run that
/// ended badly. The welcome tour, which WPF puts before that question the
/// first time, comes in batch 21.
/// </summary>
public static class StartupNotices
{
    public static void Show(
        ISettingsStore settings, Action showFirstAbout, Func<Task> offerBiblePackage, Action askAfterCrash)
    {
        if (OneTimeNotice.ShouldShow(settings, AppInfo.AboutSeenKey))
            showFirstAbout();

        // Not waited for, as in WPF: the import window it may open is its own.
        _ = offerBiblePackage();

        askAfterCrash();
    }
}
