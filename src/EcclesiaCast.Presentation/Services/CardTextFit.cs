namespace EcclesiaCast.Presentation.Services;

/// <summary>
/// The size of the text on a slide card: every card keeps the same size, so a
/// long verse reads smaller instead of being cut. Each window measures with its
/// own text engine; the steps and the smallest size are these.
/// </summary>
public static class CardTextFit
{
    public const double MinSize = 7;

    private const double Step = 0.5;

    /// <summary>
    /// The biggest size, from <paramref name="max"/> down in half points, whose
    /// text is no taller than <paramref name="room"/>; <see cref="MinSize"/>
    /// when none fits.
    /// </summary>
    public static double Size(double max, double room, Func<double, double> heightAt)
    {
        var size = max;
        for (; size > MinSize; size -= Step)
        {
            if (heightAt(size) <= room)
                break;
        }

        return size;
    }
}
