namespace EcclesiaCast.Core.Ui;

/// <summary>
/// What the card of one step says besides its title and its text: the number,
/// and the buttons there are with their words.
/// </summary>
public sealed record TourCard(string? Count, string Next, bool ShowBack, string Skip, bool ShowSkip)
{
    public static TourCard Of(TourRun run, IReadOnlyList<TourStep> steps, int index, bool welcome)
    {
        ArgumentNullException.ThrowIfNull(run);
        var first = run.IsFirst(index);
        var last = run.IsLast(index);
        // «3 de 9», with the total fixed since the tour started.
        var count = run.Count(steps, index);
        return new TourCard(
            count is { } c ? $"{c.Number} de {c.Total}" : null,
            welcome && first ? "Empezar el recorrido" : last ? "Terminar" : "Siguiente",
            !(first || (welcome && last)),
            welcome && first ? "Ahora no" : welcome ? "Saltar el recorrido" : "Salir del tutorial",
            !last);
    }
}

/// <summary>The keys the tour tells apart.</summary>
public enum TourKey
{
    Escape,
    Enter,
    Space,
    Right,
    Left,
    Tab,
    Other,
}

/// <summary>What a key pressed while the tour is on does.</summary>
public enum TourKeyAction
{
    /// <summary>Not the tour's: the card's button, or moving between its buttons.</summary>
    LeaveIt,
    Next,
    Back,
    Stop,

    /// <summary>Taken and thrown away: it must not reach what is behind the tour.</summary>
    Swallow,
}

/// <summary>
/// Arrows and Enter move, Esc closes. Every other key is swallowed too, so F1
/// or Esc never reach the projection behind the tour.
/// </summary>
public static class TourKeys
{
    public static TourKeyAction For(TourKey key, bool onCardButton) => key switch
    {
        TourKey.Escape => TourKeyAction.Stop,
        // On «Atrás» or «Saltar», the button itself answers.
        TourKey.Enter or TourKey.Space => onCardButton ? TourKeyAction.LeaveIt : TourKeyAction.Next,
        TourKey.Right => TourKeyAction.Next,
        TourKey.Left => TourKeyAction.Back,
        TourKey.Tab => TourKeyAction.LeaveIt,
        _ => TourKeyAction.Swallow,
    };
}
