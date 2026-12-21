using EcclesiaCast.Desktop.Controls;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// A clock for the movements of <see cref="Tweens"/> that only goes forward
/// when the test says so (batch 28j): the start, the middle and the end of a
/// transition are drawn without waiting for the real time, so a busy computer
/// never makes these tests fail. It starts at the real time, so a movement
/// begun before it neither jumps nor stalls; put back when disposed.
/// </summary>
internal sealed class ManualTweenClock : IDisposable
{
    public ManualTweenClock()
    {
        Time = Tweens.RealNow();
        Tweens.Now = () => Time;
    }

    public TimeSpan Time { get; private set; }

    /// <summary>Moves the clock and draws every movement where it is now.</summary>
    public void Advance(TimeSpan by)
    {
        Time += by;
        Tweens.Step();
    }

    public void Advance(double milliseconds) => Advance(TimeSpan.FromMilliseconds(milliseconds));

    public void Dispose()
    {
        Tweens.Now = Tweens.RealNow;
        Tweens.Step();
    }
}
