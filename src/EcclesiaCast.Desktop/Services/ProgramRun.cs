using EcclesiaCast.Core.Feedback;
using EcclesiaCast.Presentation.Services;
using Microsoft.Extensions.DependencyInjection;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// This run of the program as the comments see it, as App.xaml.cs of WPF
/// starts it: the session that counts the openings and the minutes
/// (<see cref="FeedbackSession"/>) and the mark that says whether the last run
/// ended on its own (<see cref="CrashMarker"/>).
/// </summary>
public sealed class ProgramRun
{
    private ProgramRun(FeedbackDialogs feedback, bool lastRunCrashed)
    {
        Feedback = feedback;
        LastRunCrashed = lastRunCrashed;
    }

    /// <summary>The comments window, from the menu, after a crash and on closing.</summary>
    public FeedbackDialogs Feedback { get; }

    /// <summary>True when the last run did not end on its own (a crash, a freeze, a forced close).</summary>
    public bool LastRunCrashed { get; }

    /// <summary>
    /// At start-up, once the services exist. Asking for the comments first
    /// makes the session: this opening is counted and the clock of the session
    /// starts (asked later, the openings and the minutes would come out wrong).
    /// Then the run is marked as open in <paramref name="dataFolder"/>.
    /// </summary>
    public static ProgramRun Begin(IServiceProvider services, string dataFolder)
    {
        var feedback = services.GetRequiredService<FeedbackDialogs>();
        var crashed = new CrashMarker(dataFolder).Begin();
        return new ProgramRun(feedback, crashed);
    }
}
