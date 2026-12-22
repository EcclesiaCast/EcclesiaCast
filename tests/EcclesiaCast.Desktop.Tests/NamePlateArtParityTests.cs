using System.Text.RegularExpressions;
using EcclesiaCast.Presentation.Services;
using static EcclesiaCast.Presentation.Services.NamePlateGlyphs;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The ready designs of the name plates are drawn in code in both programs
/// (<c>NamePlateArt</c>); WPF's file is the model (batch 28m, rule 11: it is not
/// touched). For each of the eight designs, and for the pieces they share
/// (photo, decorations, QR…), what the Avalonia file writes is read against
/// WPF's: the measures (paddings, radii, sizes), the colours, the weights of the
/// letters and the options of the style each one reads. A number or an option
/// changed on one side only fails here. The icons and corner shapes are the
/// same text in <see cref="NamePlateGlyphs"/>, checked against WPF's strings.
/// </summary>
public sealed partial class NamePlateArtParityTests
{
    private static readonly string[] Designs =
        ["GradientPhoto", "Blocks", "PhotoCard", "Event", "Message", "Song", "Social", "Elegant"];

    private static readonly string[] Pieces =
        ["Name", "Role", "Text", "Box", "Back", "Readable", "Photo", "Decorations", "Qr", "Spaced", "Shadowed"];

    [GeneratedRegex(@"new Thickness\(([^)]*)\)")]
    private static partial Regex Thickness();

    [GeneratedRegex(@"CornerRadius\(([^)]*)\)")]
    private static partial Regex Radius();

    [GeneratedRegex("\"(#[0-9A-Fa-f]{6})\"")]
    private static partial Regex Colour();

    [GeneratedRegex(@"FontWeights?\.(\w+)")]
    private static partial Regex Weight();

    [GeneratedRegex(@"style\.(\w+)")]
    private static partial Regex Option();

    [GeneratedRegex(@"(?<![\w.#""])\d+(?:\.\d+)?(?![\w""])")]
    private static partial Regex Number();

    [Theory]
    [MemberData(nameof(Methods))]
    public void Each_design_and_piece_has_the_measures_colours_and_options_of_wpf(string method)
    {
        var wpf = Body(WpfCode, method);
        var mac = Body(MacCode, method);
        Assert.NotEmpty(wpf);
        Assert.NotEmpty(mac);

        Assert.Equal(Tokens(Thickness(), wpf), Tokens(Thickness(), mac));
        Assert.Equal(Tokens(Radius(), wpf), Tokens(Radius(), mac));
        Assert.Equal(Tokens(Colour(), wpf), Tokens(Colour(), mac));
        Assert.Equal(Tokens(Weight(), wpf), Tokens(Weight(), mac));
        Assert.Equal(Tokens(Option(), wpf), Tokens(Option(), mac));
        Assert.Equal(Numbers(wpf), Numbers(mac));
    }

    public static TheoryData<string> Methods() => [.. Designs.Concat(Pieces)];

    [Fact]
    public void The_icons_and_the_corner_shapes_are_the_drawings_of_wpf()
    {
        // WPF writes the long ones in two pieces: «"…" + "…"».
        var wpf = Regex.Replace(WpfCode, "\"\\s*\\+\\s*\"", "");
        var wpfPaths = Regex.Matches(wpf, "\"([MF][^\"]{10,})\"").Select(m => m.Groups[1].Value).ToHashSet();

        var ours = new List<string> { CornerTopLeft, CornerBottomRight };
        ours.AddRange(Person.Select(s => s.Path));
        foreach (var icon in Enum.GetValues<EcclesiaCast.Core.Presentation.NamePlateIcon>())
            ours.AddRange(Icon(icon).Select(s => s.Path));

        Assert.NotEmpty(wpfPaths);
        Assert.Equal(wpfPaths.Order(), ours.ToHashSet().Order());

        // And the colour of the Christmas shapes.
        foreach (var shape in Icon(EcclesiaCast.Core.Presentation.NamePlateIcon.Christmas))
            Assert.Contains($"(\"{shape.Color}\", \"", wpf);
    }

    [Fact]
    public void Every_design_of_the_style_is_drawn_by_both()
    {
        foreach (var design in Enum.GetValues<EcclesiaCast.Core.Presentation.NamePlateDesign>()
                     .Where(d => d != EcclesiaCast.Core.Presentation.NamePlateDesign.Classic
                         && d != EcclesiaCast.Core.Presentation.NamePlateDesign.GradientPhoto))
        {
            Assert.Contains($"NamePlateDesign.{design} =>", WpfCode);
            Assert.Contains($"NamePlateDesign.{design} =>", MacCode);
        }
    }

    // ── Reading the two files ────────────────────────────────────

    private static string WpfCode => File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.App", "Controls", "NamePlateArt.cs"));

    private static string MacCode => File.ReadAllText(Path.Combine(Root, "src", "EcclesiaCast.Desktop", "Controls", "NamePlateArt.cs"));

    /// <summary>The lines of one method of the painter (they all sit eight spaces in).</summary>
    private static string Body(string source, string method)
    {
        var lines = source.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
        var start = lines.FindIndex(l =>
            Regex.IsMatch(l, @"^        (?:private|public)\b[^=(]*\b" + method + @"\("));
        if (start < 0)
            return string.Empty;

        var body = new List<string>();
        var braces = false;
        for (var i = start; i < lines.Count; i++)
        {
            body.Add(lines[i]);
            braces |= lines[i].Contains('{');
            if (lines[i] is "        }" or "        };" || (!braces && lines[i].TrimEnd().EndsWith(';')))
                break;
        }

        return string.Join('\n', body);
    }

    private static List<string> Tokens(Regex regex, string text) =>
        [.. regex.Matches(text).Select(m => Regex.Replace(m.Groups[1].Value, @"\s+", "")).Order()];

    /// <summary>The numbers of the code, but the ones every gradient and shade writes in both (0, 1, 0.5, 90).</summary>
    private static List<string> Numbers(string code)
    {
        var noStrings = Regex.Replace(code, "\"[^\"]*\"", "\"\"");
        return [.. Number().Matches(noStrings).Select(m => m.Value).Where(v => v is not ("0" or "1" or "0.5" or "90")).Order()];
    }

    private static string Root
    {
        get
        {
            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "EcclesiaCast.slnx")))
                folder = folder.Parent;
            return folder!.FullName;
        }
    }
}
