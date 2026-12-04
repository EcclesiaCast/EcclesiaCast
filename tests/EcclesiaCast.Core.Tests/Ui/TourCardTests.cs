using EcclesiaCast.Core.Ui;

namespace EcclesiaCast.Core.Tests.Ui;

/// <summary>What the card of a step of the tour says, its keys and where it keeps to.</summary>
public class TourCardTests
{
    private static readonly IReadOnlyList<TourStep> Three =
        [new(null, "Hola", "uno"), new("songs", "Canciones", "dos"), new(null, "Listo", "tres")];

    [Fact]
    public void The_welcome_tour_greets_counts_its_parts_and_says_goodbye()
    {
        var run = TourRun.ForWelcome(Three, _ => true);

        Assert.Equal(new TourCard(null, "Empezar el recorrido", false, "Ahora no", true), TourCard.Of(run, Three, 0, true));
        Assert.Equal(new TourCard("1 de 1", "Siguiente", true, "Saltar el recorrido", true), TourCard.Of(run, Three, 1, true));
        Assert.Equal(new TourCard(null, "Terminar", false, "Saltar el recorrido", false), TourCard.Of(run, Three, 2, true));
    }

    [Fact]
    public void A_tutorial_counts_every_step_and_can_go_back_from_the_last()
    {
        var run = TourRun.ForTutorial(Three);

        Assert.Equal(new TourCard("1 de 3", "Siguiente", false, "Salir del tutorial", true), TourCard.Of(run, Three, 0, false));
        Assert.Equal(new TourCard("3 de 3", "Terminar", true, "Salir del tutorial", false), TourCard.Of(run, Three, 2, false));
    }

    [Theory]
    [InlineData(TourKey.Escape, false, TourKeyAction.Stop)]
    [InlineData(TourKey.Escape, true, TourKeyAction.Stop)]
    [InlineData(TourKey.Enter, false, TourKeyAction.Next)]
    [InlineData(TourKey.Enter, true, TourKeyAction.LeaveIt)]
    [InlineData(TourKey.Space, false, TourKeyAction.Next)]
    [InlineData(TourKey.Space, true, TourKeyAction.LeaveIt)]
    [InlineData(TourKey.Right, true, TourKeyAction.Next)]
    [InlineData(TourKey.Left, false, TourKeyAction.Back)]
    [InlineData(TourKey.Tab, false, TourKeyAction.LeaveIt)]
    [InlineData(TourKey.Other, false, TourKeyAction.Swallow)]
    public void The_keys_move_close_or_go_nowhere(TourKey key, bool onCardButton, TourKeyAction expected) =>
        Assert.Equal(expected, TourKeys.For(key, onCardButton));

    [Fact]
    public void The_card_keeps_to_the_side_another_window_left_free()
    {
        var area = new TourBox(0, 0, 1280, 760);

        Assert.Equal(area, WelcomeTour.CardArea(area, default, 360, 16));
        // A window on the right: the card has the room to its left.
        Assert.Equal(new TourBox(0, 0, 700, 760), WelcomeTour.CardArea(area, new TourBox(700, 100, 560, 500), 360, 16));
        // On the left: the room to its right.
        Assert.Equal(new TourBox(500, 0, 780, 760), WelcomeTour.CardArea(area, new TourBox(20, 100, 480, 500), 360, 16));
        // Never narrower than the card and its gaps.
        Assert.Equal(new TourBox(0, 0, 392, 760), WelcomeTour.CardArea(area, new TourBox(200, 0, 1080, 760), 360, 16));
    }
}
