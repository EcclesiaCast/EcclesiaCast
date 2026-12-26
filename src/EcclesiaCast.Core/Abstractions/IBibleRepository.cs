using EcclesiaCast.Core.Bible;

namespace EcclesiaCast.Core.Abstractions;

public sealed record BibleVersionInfo(int Id, string Name, string Abbreviation, string Language, int VerseCount);

public sealed record BibleVerseResult(int BookNumber, string BookName, int Chapter, int Verse, string Text)
{
    /// <summary>What goes between chapter and verse; a list in Italian shows a comma.</summary>
    public string VerseSeparator { get; init; } = ":";

    public string Reference => $"{BookName} {Chapter}{VerseSeparator}{Verse}";
}

public interface IBibleRepository
{
    IReadOnlyList<BibleVersionInfo> GetVersions();

    BibleVersionInfo Import(string name, string abbreviation, string language, ParsedBible parsed);

    /// <summary>
    /// Changes a version's name and abbreviation. Playlist passages carry the
    /// abbreviation in their caption («Juan 3:16 (RVR1960)»), so they follow.
    /// </summary>
    void UpdateVersion(int versionId, string name, string abbreviation);

    void DeleteVersion(int versionId);

    /// <summary>
    /// A new copy of a version takes the place of the old one: the playlist
    /// passages that used the old one move to the new one, and the old one is
    /// deleted.
    /// </summary>
    void ReplaceVersion(int oldVersionId, int newVersionId);

    /// <summary>
    /// Every book and verse of a version as it would be parsed from a file —
    /// what Export writes, and what importing the file again gives back.
    /// </summary>
    ParsedBible ReadVersion(int versionId);

    /// <summary>Canonical book numbers (1–66) present in this version, in Bible order.</summary>
    IReadOnlyList<int> GetAvailableBookNumbers(int versionId);

    /// <summary>
    /// The books of this version with the name each one has in it («Genesi»
    /// in an Italian Bible), keyed by canonical number, in Bible order.
    /// </summary>
    IReadOnlyList<(int Number, string Name)> GetBookNames(int versionId);

    /// <summary>Chapter numbers available for a book in this version, in order.</summary>
    IReadOnlyList<int> GetChapterNumbers(int versionId, int bookNumber);

    /// <summary>Verses for a reference: a single verse, a range, or the whole chapter (null start).</summary>
    IReadOnlyList<BibleVerseResult> GetPassage(int versionId, BibleReference reference);

    IReadOnlyList<BibleVerseResult> SearchText(int versionId, string query, int limit = 60);
}
