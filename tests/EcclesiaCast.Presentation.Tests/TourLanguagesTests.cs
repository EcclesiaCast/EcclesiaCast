using EcclesiaCast.Core.Ui;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.Tests;

/// <summary>The language is one for the whole program: alone, so no other test reads it.</summary>
[CollectionDefinition("language", DisableParallelization = true)]
public sealed class LanguageCollection;

/// <summary>The welcome tour of the other languages lights the same parts as the Spanish one.</summary>
[Collection("language")]
public class TourLanguagesTests
{
    [Theory]
    [InlineData("es")]
    [InlineData("pt-BR")]
    [InlineData("en")]
    [InlineData("it")]
    public void The_welcome_tour_keeps_its_steps_and_targets(string language)
    {
        try
        {
            UiLanguage.Apply(language);
            var steps = WelcomeTour.Steps.Select(CoreTexts.WelcomeStep).ToList();

            Assert.Equal(WelcomeTour.Steps.Select(s => s.Target), steps.Select(s => s.Target));
            Assert.All(steps.Zip(WelcomeTour.Steps), pair =>
            {
                if (language == "es")
                    Assert.Equal(pair.Second, pair.First);
                else
                    Assert.NotEqual(pair.Second.Text, pair.First.Text);
                Assert.Equal(pair.Second.MacText is null, pair.First.MacText is null);
                Assert.True(pair.First.Text.Length <= WelcomeTour.MaxTextLength, pair.First.Text);
                Assert.True((pair.First.MacText?.Length ?? 0) <= WelcomeTour.MaxTextLength, pair.First.MacText);
            });

            var run = TourRun.ForTutorial(steps);
            var spanish = TourCard.Of(run, steps, 0, true);
            var card = CoreTexts.TourCardOf(run, steps, 0, true);
            Assert.Equal(spanish.ShowSkip, card.ShowSkip);
            if (language == "es")
                Assert.Equal(spanish, card);
        }
        finally
        {
            UiLanguage.Apply("es");
        }
    }
}
