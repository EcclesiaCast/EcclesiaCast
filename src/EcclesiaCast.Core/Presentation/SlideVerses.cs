namespace EcclesiaCast.Core.Presentation;

/// <summary>How the verse slides of a sermon look.</summary>
public enum VerseLook
{
    /// <summary>With the sermon's design: the words in its box and the reference in a box of its own.</summary>
    Sermon,

    /// <summary>As the Bible tab projects them: the Bible's theme, with the reference as its caption.</summary>
    Bible,
}

/// <summary>
/// The verses a sermon's slide shows (one chapter, <see cref="First"/> to
/// <see cref="Last"/>) and the passage they belong to: every slide added
/// together («Juan 2:3-7», two verses a slide) shares the same
/// <see cref="Passage"/> key, how many verses go on each and the look.
/// With a <see cref="SecondVersion"/> the slide also shows the same verses
/// in that Bible (<see cref="SecondText"/>), as the Bible tab shows two
/// versions together: «[RVR] …» and «[NTV] …». Since the tanda N (1.6.1)
/// the second version goes in a box of its own (<see cref="SecondInBox"/>,
/// the box marked <see cref="SlideTextBox.SecondVersion"/>), so each version
/// has its own letter; the slides made before it draw it under the first.
/// </summary>
public sealed record SlideVerses(
    string Passage,
    int BookNumber,
    string BookName,
    int Chapter,
    int First,
    int Last,
    int PerSlide = 1,
    VerseLook Look = VerseLook.Sermon,
    string? Version = null,
    string? SecondVersion = null,
    string? SecondText = null,
    bool SecondInBox = false)
{
    /// <summary>«Juan 2:3» or «Juan 2:3-4».</summary>
    public string Reference => First == Last
        ? $"{BookName} {Chapter}:{First}"
        : $"{BookName} {Chapter}:{First}-{Last}";
}
