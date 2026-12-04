using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Core.Tests.Presentation;

public class PointedWordsTests
{
    private const string Verse = "Porque de tal manera amó Dios\nal mundo, que ha dado.";

    private static string? Marked(int? from, int? to) =>
        PointedWords.Marked(Verse, from, to) is { } span ? Verse.Substring(span.Start, span.Length) : null;

    private static int At(string word) => Verse.IndexOf(word, StringComparison.Ordinal);

    [Fact]
    public void AClickInsideAWordTakesTheWord() => Assert.Equal("manera", Marked(At("manera") + 2, At("manera") + 2));

    [Fact]
    public void AClickJustAfterAWordTakesIt() => Assert.Equal("Dios", Marked(At("Dios") + 4, At("Dios") + 4));

    [Fact]
    public void AClickAfterTheLastPointTakesTheLastWord() => Assert.Equal("dado", Marked(Verse.Length, Verse.Length));

    [Fact]
    public void ADragTakesWholeWordsInEitherDirection()
    {
        var expected = "tal manera amó";
        Assert.Equal(expected, Marked(At("tal") + 1, At("amó") + 1));
        Assert.Equal(expected, Marked(At("amó") + 1, At("tal") + 1));
    }

    [Fact]
    public void APhraseGoesOverTheEndOfALine() => Assert.Equal("Dios\nal", Marked(At("Dios"), At("al mundo") + 1));

    [Fact]
    public void WithOnePointOffTheTextTheOtherCountsAlone()
    {
        Assert.Equal("mundo", Marked(null, At("mundo") + 1));
        Assert.Equal("mundo", Marked(At("mundo") + 1, null));
    }

    [Fact]
    public void BothPointsOffTheTextTakeNothing()
    {
        Assert.Null(Marked(null, null));
        Assert.Null(PointedWords.Marked("", 0, 0));
    }

    [Fact]
    public void ApostrophesAndHyphensBelongToTheWord()
    {
        const string text = "d'amor y Beth-el";
        Assert.Equal(new TextSpan(0, 6), PointedWords.Marked(text, 1, 1));
        Assert.Equal(new TextSpan(9, 7), PointedWords.Marked(text, 15, 15));
    }

    [Fact]
    public void SignsAloneMarkNothing() => Assert.Null(PointedWords.Marked("uno , dos", 4, 5));

    [Fact]
    public void WhatIsSweptKeepsItsSpaces()
    {
        // While dragging, the selection shows what is under the mouse; the
        // mark left on the screen leaves the edge spaces out.
        Assert.Equal(new TextSpan(4, 4), PointedWords.Swept("uno, dos", 4, 6));
        Assert.Equal(new TextSpan(5, 3), PointedWords.Marked("uno, dos", 4, 6));
    }
}
