using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Tests.Presentation;

/// <summary>A countdown and the words of a song or verse never share the screen.</summary>
public class CountdownOverWordsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    private static Countdown Five(bool onScreen = true) =>
        Countdown.ForMinutes(5, Now, "Empezamos en", "¡Bienvenidos!") with { OnScreen = onScreen };

    [Fact]
    public void Starting_a_countdown_takes_the_words_off()
    {
        var service = new PresentationService();
        service.GoLive(new SlideContent("Sublime gracia"));

        service.StartCountdown(Five());

        Assert.Null(service.CurrentSlide);
        Assert.Equal(OutputState.Clear, service.State);
        service.ToggleClear();
        Assert.Null(service.CurrentSlide);
    }

    [Fact]
    public void The_logo_behind_the_countdown_stays()
    {
        var service = new PresentationService();
        service.GoLive(new SlideContent("Sublime gracia"));
        service.ShowState(OutputState.Logo);

        service.StartCountdown(Five());

        Assert.Equal(OutputState.Logo, service.State);
        Assert.Null(service.CurrentSlide);
    }

    [Fact]
    public void Putting_words_up_takes_the_countdown_off()
    {
        var service = new PresentationService();
        service.StartCountdown(Five());

        service.GoLive(new SlideContent("Juan 3:16"));

        Assert.Null(service.Countdown);
        Assert.Equal(OutputState.Content, service.State);
    }

    [Fact]
    public void A_countdown_only_for_the_stream_leaves_the_projector_alone()
    {
        var service = new PresentationService();
        service.GoLive(new SlideContent("Sublime gracia"));

        service.StartCountdown(Five(onScreen: false));
        service.GoLive(new SlideContent("Segunda estrofa"));

        Assert.NotNull(service.Countdown);
        Assert.Equal("Segunda estrofa", service.CurrentSlide?.MainText);
    }
}
