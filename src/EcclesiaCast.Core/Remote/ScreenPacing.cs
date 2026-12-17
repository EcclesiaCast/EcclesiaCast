namespace EcclesiaCast.Core.Remote;

/// <summary>
/// How often the picture of the output is taken for «/salida/pantalla». Taking
/// it costs time on the thread that draws the program, so the pace follows what
/// the last one cost: on a slow notebook the stream gets fewer pictures instead
/// of the service getting a sluggish program.
/// </summary>
public static class ScreenPacing
{
    /// <summary>After this long with the same picture it is looked at less often.</summary>
    public static readonly TimeSpan IdleAfter = TimeSpan.FromSeconds(2);

    public static TimeSpan Interval(TimeSpan lastCost, TimeSpan unchanged, bool lowPerformance)
    {
        var floor = lowPerformance ? 500 : unchanged >= IdleAfter ? 300 : 125;

        // Never more than a fifth of the time taking pictures, and never less
        // than one a second.
        var ms = Math.Clamp(lastCost.TotalMilliseconds * 5, floor, 1000);
        return TimeSpan.FromMilliseconds(ms);
    }

    /// <summary>The longer side, in pixels, of the picture sent to the stream.</summary>
    public static int LongSide(bool lowPerformance) => lowPerformance ? 960 : 1280;
}
