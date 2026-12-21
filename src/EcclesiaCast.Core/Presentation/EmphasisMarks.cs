namespace EcclesiaCast.Core.Presentation;

/// <summary>
/// Where the stressed words of a slide's main text are (see
/// <see cref="EcclesiaCast.Core.Songs.LyricEmphasis"/>): they are drawn in
/// the theme's second typeface. Immutable, with value equality, so a slide
/// with the same marks counts as the same slide.
/// </summary>
public sealed class EmphasisMarks : IEquatable<EmphasisMarks>
{
    public static EmphasisMarks None { get; } = new([]);

    public EmphasisMarks(IEnumerable<TextSpan> spans) =>
        Spans = spans.Where(s => s.Start >= 0 && s.Length > 0).OrderBy(s => s.Start).ToList();

    public IReadOnlyList<TextSpan> Spans { get; }

    public bool IsEmpty => Spans.Count == 0;

    /// <summary>The marks that fall inside a text of <paramref name="length"/> characters.</summary>
    public IReadOnlyList<TextSpan> Within(int length) =>
        Spans.Where(s => s.Start < length)
            .Select(s => new TextSpan(s.Start, Math.Min(s.Length, length - s.Start)))
            .ToList();

    public bool Equals(EmphasisMarks? other) =>
        other is not null && Spans.SequenceEqual(other.Spans);

    public override bool Equals(object? obj) => Equals(obj as EmphasisMarks);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var span in Spans)
            hash.Add(span);
        return hash.ToHashCode();
    }
}
