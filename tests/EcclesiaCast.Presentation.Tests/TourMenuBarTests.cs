using EcclesiaCast.Core.Ui;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>
/// On a Mac the menu is up in the system's bar (batch 22b): a step of a
/// tutorial or of the tour about one of its menus shows its card alone,
/// without opening or lighting anything. On Windows nothing changes.
/// </summary>
public class TourMenuBarTests
{
    private static readonly Feature[] NotOnTheMac =
        [Feature.YouTubeBrowser, Feature.YouTubeTools, Feature.WebPanel, Feature.WindowCapture];

    [Fact]
    public void On_the_Mac_no_step_opens_or_lights_a_menu_of_the_bar()
    {
        var mac = new MacLike(NotOnTheMac);
        var steps = TourParts.StepsHere(WelcomeTour.Steps, mac)
            .Concat(TutorialFile.LoadBuiltIn().SelectMany(t => TourParts.StepsHere(t.Steps, mac)))
            .ToList();

        Assert.DoesNotContain(steps, s => s.Open?.StartsWith(TourActions.MenuPrefix, StringComparison.Ordinal) == true);
        Assert.DoesNotContain(steps, s => s.Target is { } t && TourParts.MenuBarParts.Contains(t));
        Assert.DoesNotContain(steps, s => s.Highlight is { } h && TourParts.MenuBarParts.Contains(h));
    }

    [Fact]
    public void The_steps_about_a_menu_stay_with_their_text_as_a_card_alone()
    {
        var mac = new MacLike(NotOnTheMac);
        var all = TutorialFile.LoadBuiltIn();
        var menuSteps = all.SelectMany(t => t.Steps)
            .Where(s => s.Open?.StartsWith(TourActions.MenuPrefix, StringComparison.Ordinal) == true)
            .ToList();
        // 03, 04, 05 and 08 open MenuBibles, MenuBackgrounds, MenuBroadcast and MenuSongs.
        Assert.Equal(4, menuSteps.Count);

        foreach (var tutorial in all)
        {
            var here = TourParts.StepsHere(tutorial.Steps, mac);
            foreach (var step in tutorial.Steps.Where(menuSteps.Contains))
            {
                // Still there, with what it says, and nothing to point at.
                var shown = Assert.Single(here, s => s.Title == (step.MacTitle ?? step.Title));
                Assert.Equal(step.MacText ?? step.Text, shown.Text);
                Assert.Null(shown.Target);
                Assert.Null(shown.Open);
                Assert.Null(shown.Highlight);
            }
        }
    }

    [Fact]
    public void A_step_that_only_lights_something_else_keeps_it()
    {
        var step = new TourStep("SongsAddButton", "Título", "Texto", Open: TourActions.AddMenu);

        Assert.Same(step, TourParts.ForSystem([step], PlatformSystem.Mac).Single());
    }

    [Fact]
    public void On_Windows_a_step_about_a_menu_opens_and_lights_it()
    {
        var step = new TourStep("MenuBibles", "Título", "Texto", Open: TourActions.MenuPrefix + "MenuBibles");

        Assert.Same(step, TourParts.ForSystem([step], PlatformSystem.Windows).Single());
        var mac = TourParts.ForSystem([step], PlatformSystem.Mac).Single();
        Assert.Equal((null, null, null), (mac.Target, mac.Open, mac.Highlight));
        Assert.Equal(("Título", "Texto"), (mac.Title, mac.Text));
    }
}
