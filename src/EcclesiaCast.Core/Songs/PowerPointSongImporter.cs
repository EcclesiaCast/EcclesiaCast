using EcclesiaCast.Core.Localization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace EcclesiaCast.Core.Songs;

/// <summary>
/// Reads a song out of a PowerPoint presentation: one presentation is one
/// song, and each slide with text is one paragraph, in the order they are
/// shown. Only the words come over, not the design.
///
/// A <c>.pptx</c> is a ZIP of XML files, so PowerPoint does not need to be
/// installed. The old <c>.ppt</c> and <c>.pps</c> are a different, binary
/// format: the app turns them into <c>.pptx</c> with PowerPoint first.
/// </summary>
public static partial class PowerPointSongImporter
{
    /// <summary>The formats read directly.</summary>
    public static IReadOnlyList<string> OpenXmlExtensions { get; } = [".pptx", ".ppsx", ".pptm", ".ppsm"];

    /// <summary>The old formats, which need PowerPoint to be converted first.</summary>
    public static IReadOnlyList<string> OldExtensions { get; } = [".ppt", ".pps"];

    /// <summary>No slide of lyrics comes anywhere near this; a bigger one is a broken or hostile file.</summary>
    private const long MaxXmlBytes = 20 * 1024 * 1024;

    private static readonly XNamespace P = "http://schemas.openxmlformats.org/presentationml/2006/main";
    private static readonly XNamespace A = "http://schemas.openxmlformats.org/drawingml/2006/main";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Rels = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace Compatibility = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    [GeneratedRegex(@"^\s*\[(?<label>[^\]]+)\]\s*$")]
    private static partial Regex TagLine();

    [GeneratedRegex(@"[ \t ]+")]
    private static partial Regex Blanks();

    /// <summary>
    /// The song in <paramref name="deck"/>. A presentation with no text (its
    /// lyrics are pictures, say) comes back with no sections.
    /// </summary>
    /// <exception cref="InvalidDataException">The file is not a presentation that can be read.</exception>
    public static Song FromStream(string fileName, Stream deck)
    {
        try
        {
            using var zip = new ZipArchive(deck, ZipArchiveMode.Read, leaveOpen: true);
            var (title, artist) = TitleAndArtist(fileName);
            return new Song
            {
                Title = title,
                Artist = artist,
                Sections = Sections(SlidePaths(zip).Select(path => SlideLines(Load(zip, path)))),
            };
        }
        catch (XmlException ex)
        {
            throw new InvalidDataException(Say.T("La presentación está dañada."), ex);
        }
    }

    /// <summary>
    /// The file name is the title, with an optional « - Artista» as in a text
    /// file. A number before the dash is a hymn number, part of the title.
    /// </summary>
    private static (string Title, string Artist) TitleAndArtist(string fileName)
    {
        var name = Path.GetFileNameWithoutExtension(fileName).Trim();
        var separator = name.IndexOf(" - ", StringComparison.Ordinal);
        if (separator > 0 && !name[..separator].Trim().All(char.IsDigit))
            return (name[..separator].Trim(), name[(separator + 3)..].Trim());

        return (name.Length > 0 ? name : "Sin título", string.Empty);
    }

    /// <summary>
    /// One section per slide that has words. Blank lines inside a slide are
    /// dropped (in the editor they would cut it in two) and a «[Coro]» line
    /// names the slides from there on, as it does in the editor.
    /// </summary>
    private static List<SongSection> Sections(IEnumerable<List<string>> slides)
    {
        var sections = new List<SongSection>();
        string? label = null;

        foreach (var slide in slides)
        {
            var lines = new List<string>();
            foreach (var line in slide)
            {
                if (TagLine().Match(line) is { Success: true } tag)
                    label = tag.Groups["label"].Value.Trim();
                else
                    lines.Add(line);
            }

            if (lines.Count == 0)
                continue;

            sections.Add(new SongSection
            {
                Order = sections.Count,
                Label = label ?? (sections.Count + 1).ToString(),
                Text = string.Join("\n", lines),
            });
        }

        return sections;
    }

    /// <summary>The slides in the order they are shown, which is not the order of their file names.</summary>
    private static List<string> SlidePaths(ZipArchive zip)
    {
        var presentation = Load(zip, "ppt/presentation.xml");
        var targets = Load(zip, "ppt/_rels/presentation.xml.rels")
            .Descendants(Rels + "Relationship")
            .Where(r => r.Attribute("Id") is not null && r.Attribute("Target") is not null)
            .ToDictionary(r => r.Attribute("Id")!.Value, r => r.Attribute("Target")!.Value);

        var paths = new List<string>();
        foreach (var slide in presentation.Descendants(P + "sldId"))
        {
            if (slide.Attribute(R + "id")?.Value is { } id && targets.TryGetValue(id, out var target))
                paths.Add(target.StartsWith('/') ? target[1..] : "ppt/" + target);
        }

        return paths;
    }

    private static XDocument Load(ZipArchive zip, string path)
    {
        var entry = zip.GetEntry(path)
            ?? throw new InvalidDataException(Say.T("El archivo no es una presentación de PowerPoint."));

        // The size written in the ZIP is checked, and the reader has its own
        // limit in case that number lies.
        if (entry.Length > MaxXmlBytes)
            throw new InvalidDataException(Say.T("La presentación está dañada."));

        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            MaxCharactersInDocument = MaxXmlBytes,
        });
        return XDocument.Load(reader);
    }

    /// <summary>The lines of one slide, top to bottom; none for a hidden slide.</summary>
    private static List<string> SlideLines(XDocument slide)
    {
        if (slide.Root?.Attribute("show")?.Value is "0" or "false")
            return [];

        var lines = new List<string>();
        if (slide.Root?.Element(P + "cSld")?.Element(P + "spTree") is { } tree)
            ReadShapes(tree, lines);
        return lines;
    }

    private static void ReadShapes(XElement parent, List<string> lines)
    {
        var shapes = Unwrap(parent.Elements())
            .Where(e => e.Name == P + "sp" || e.Name == P + "grpSp" || e.Name == P + "graphicFrame")
            .ToList();

        // The file lists shapes back to front, which need not be how they are
        // read. When all of them say where they are, they are read from the top
        // down; a placeholder that takes its place from the layout does not,
        // and then the order of the file is the best there is.
        var places = shapes.Select(Place).ToList();
        if (places.All(p => p is not null))
        {
            shapes = shapes.Zip(places)
                .OrderBy(s => s.Second!.Value.Y)
                .ThenBy(s => s.Second!.Value.X)
                .Select(s => s.First)
                .ToList();
        }

        foreach (var shape in shapes)
        {
            if (shape.Name == P + "grpSp")
            {
                ReadShapes(shape, lines);
            }
            else if (shape.Name == P + "sp")
            {
                if (!IsPageFurniture(shape) && shape.Element(P + "txBody") is { } body)
                    ReadText(body, lines);
            }
            else
            {
                // A table: its cells hold text bodies of their own.
                foreach (var body in shape.Descendants(A + "txBody"))
                    ReadText(body, lines);
            }
        }
    }

    /// <summary>
    /// Newer PowerPoint features come twice, as a «Choice» and as a «Fallback»
    /// for old readers: only one of the two is read.
    /// </summary>
    private static IEnumerable<XElement> Unwrap(IEnumerable<XElement> elements)
    {
        foreach (var element in elements)
        {
            if (element.Name != Compatibility + "AlternateContent")
            {
                yield return element;
                continue;
            }

            var branch = element.Element(Compatibility + "Choice") ?? element.Element(Compatibility + "Fallback");
            if (branch is null)
                continue;

            foreach (var inner in Unwrap(branch.Elements()))
                yield return inner;
        }
    }

    private static (long Y, long X)? Place(XElement shape)
    {
        var transform = shape.Element(P + "spPr")?.Element(A + "xfrm")
            ?? shape.Element(P + "grpSpPr")?.Element(A + "xfrm")
            ?? shape.Element(P + "xfrm");
        var offset = transform?.Element(A + "off");
        return long.TryParse(offset?.Attribute("x")?.Value, out var x)
            && long.TryParse(offset?.Attribute("y")?.Value, out var y)
            ? (y, x)
            : null;
    }

    /// <summary>The date, the footer, the page number and the header are not part of the lyrics.</summary>
    private static bool IsPageFurniture(XElement shape) =>
        shape.Element(P + "nvSpPr")?.Element(P + "nvPr")?.Element(P + "ph")?.Attribute("type")?.Value
            is "dt" or "ftr" or "sldNum" or "hdr";

    private static void ReadText(XElement body, List<string> lines)
    {
        foreach (var paragraph in body.Elements(A + "p"))
        {
            var text = new StringBuilder();
            foreach (var piece in Unwrap(paragraph.Elements()))
            {
                if (piece.Name == A + "r" || (piece.Name == A + "fld" && !IsAutomaticField(piece)))
                    text.Append(piece.Element(A + "t")?.Value);
                else if (piece.Name == A + "br")
                    text.Append('\n');
                else if (piece.Name == A + "tab")
                    text.Append(' ');
            }

            foreach (var raw in text.ToString().Split('\n', '\r', '\v'))
            {
                var line = Blanks().Replace(raw, " ").Trim();
                if (line.Length > 0)
                    lines.Add(line);
            }
        }
    }

    private static bool IsAutomaticField(XElement field) =>
        field.Attribute("type")?.Value is { } type
        && (type == "slidenum" || type.StartsWith("datetime", StringComparison.Ordinal));
}
