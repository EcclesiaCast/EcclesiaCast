namespace EcclesiaCast.Core.Displays;

/// <summary>
/// The nine places an area can be put in its output from a list (punto 14 de
/// la 1.7.0-prueba.1): «Arriba a la izquierda» to «Abajo a la derecha», in
/// reading order (0 is top left, 4 the middle, 8 bottom right). The operator
/// picks one and the program works out «Desde la izquierda» and «Desde arriba».
/// </summary>
public static class OutputAreaPlacement
{
    /// <summary>The area, same size, moved to the place <paramref name="anchor"/> (0 to 8) of the output.</summary>
    public static OutputArea Place(OutputArea area, int anchor, int screenWidth, int screenHeight)
    {
        if (anchor is < 0 or > 8 || screenWidth <= 0 || screenHeight <= 0)
            return area;

        var fitted = area.FitIn(screenWidth, screenHeight);
        var x = Offset(anchor % 3, screenWidth - fitted.Width);
        var y = Offset(anchor / 3, screenHeight - fitted.Height);
        return fitted with { X = x, Y = y };
    }

    /// <summary>
    /// The place of the list the area is in, or null when its numbers were
    /// written by hand and match none. An area as wide as the output counts
    /// as being on the left (and as tall, at the top): every place says the same.
    /// </summary>
    public static int? AnchorOf(OutputArea area, int screenWidth, int screenHeight)
    {
        var column = Step(area.X, screenWidth - area.Width);
        var row = Step(area.Y, screenHeight - area.Height);
        return column is { } c && row is { } r ? r * 3 + c : null;
    }

    /// <summary>0 at the start, half of what is left in the middle (rounded down), all of it at the end.</summary>
    private static int Offset(int step, int room) => step switch
    {
        1 => room / 2,
        2 => room,
        _ => 0,
    };

    private static int? Step(int offset, int room)
    {
        for (var step = 0; step < 3; step++)
        {
            if (Offset(step, room) == offset)
                return step;
        }

        return null;
    }
}
