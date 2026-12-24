using System.Globalization;
using System.Xml.Linq;
using EcclesiaCast.Presentation.Rendering;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Tanda 28n: WPF's sermon design editor keeps its logic in its code-behind
/// (SermonDesignWindow.xaml.cs, not moved: rule 11); the Mac's is
/// <see cref="SermonDesignEditor"/>. This reads WPF's files, as
/// <see cref="TransitionParityTests"/> does, so a change of options, defaults
/// or limits on one side only fails: the kinds and their blocks, the clamps,
/// the colours a card and a gradient start with, the angles, the names of a
/// retouched design, and the order and values of the fields of both windows.
/// </summary>
public sealed class SermonDesignParityTests
{
    private static readonly string Code = Wpf("SermonDesignWindow.xaml.cs");

    [Fact]
    public void The_kinds_and_their_blocks_are_those_of_WPF()
    {
        foreach (var (title, parts) in SermonDesignEditor.Kinds)
        {
            var line = $"(\"{title}\", [{string.Join(", ", parts.Select(p => $"(SermonPartKind.{p.Kind}, \"{p.Name}\")"))}])";
            Assert.Contains(line, Code, StringComparison.Ordinal);
        }

        Assert.Equal(3, SermonDesignEditor.Kinds.Count);
    }

    [Fact]
    public void The_limits_are_those_of_WPF()
    {
        Assert.Contains($"Math.Clamp(SizeField.Value, {N(SermonDesignEditor.MinSize)}, {N(SermonDesignEditor.MaxSize)})", Code, StringComparison.Ordinal);
        Assert.Contains($"Math.Clamp(width, {N(SermonDesignEditor.MinWidth)}, SlideTextFit.CanvasWidth)", Code, StringComparison.Ordinal);
        Assert.Contains($"Math.Min({N(SermonDesignEditor.SideMargin)}, (SlideTextFit.CanvasWidth - width) / 2)", Code, StringComparison.Ordinal);
        Assert.Contains($"TopSlider.Maximum = SlideTextFit.CanvasHeight - {N(SermonDesignEditor.TopRoom)};", Code, StringComparison.Ordinal);
        Assert.Contains($"Math.Min(HeightSlider.Value, SlideTextFit.CanvasHeight - {N(SermonDesignEditor.HeightRoom)})", Code, StringComparison.Ordinal);
        Assert.Contains("Math.Clamp(TopSlider.Value, 0, SlideTextFit.CanvasHeight - height)", Code, StringComparison.Ordinal);
        Assert.Equal(1920, SlideTextFit.CanvasWidth);
    }

    [Fact]
    public void The_colours_a_card_a_stroke_and_a_gradient_start_with_are_those_of_WPF()
    {
        Assert.Contains($"SermonDesign.IsLight(_design.Background) ? \"{SermonDesignEditor.FillOnLight}\" : \"{SermonDesignEditor.FillOnDark}\"", Code, StringComparison.Ordinal);
        Assert.Contains("_bar = part.Bar ?? _design.Accent;", Code, StringComparison.Ordinal);
        Assert.Contains($"picked.Length == 7 ? \"{SermonDesignEditor.FillAlpha}\" + picked[1..] : picked", Code, StringComparison.Ordinal);
        var factor = N(SermonDesignEditor.DarkerFactor);
        Assert.Contains($"$\"#{{(byte)(c.R * {factor}):X2}}{{(byte)(c.G * {factor}):X2}}{{(byte)(c.B * {factor}):X2}}\"", Code, StringComparison.Ordinal);
        Assert.Contains("return \"#000000\";", Code, StringComparison.Ordinal);
    }

    [Fact]
    public void The_way_of_the_gradient_and_its_angles_are_those_of_WPF()
    {
        Assert.Contains("WaySide.IsChecked = angle is < 22.5 or > 157.5;", Code, StringComparison.Ordinal);
        Assert.Contains("WayDown.IsChecked = angle is > 67.5 and < 112.5;", Code, StringComparison.Ordinal);
        Assert.Contains("Angle = WaySide.IsChecked == true ? 0 : WayDiagonal.IsChecked == true ? 45 : 90,", Code, StringComparison.Ordinal);
    }

    [Fact]
    public void What_is_saved_is_named_as_in_WPF()
    {
        Assert.Contains($"!design.Name.EndsWith(\"{SermonDesignEditor.RetouchedMark}\", StringComparison.Ordinal)", Code, StringComparison.Ordinal);
        Assert.Contains($"Name = $\"{{_request.Design.Name}} {SermonDesignEditor.RetouchedMark}\",", Code, StringComparison.Ordinal);
        Assert.Contains("Description = $\"Retocado a partir de «{_request.Design.Name}»\",", Code, StringComparison.Ordinal);
        Assert.Contains("OwnSermonDesigns.UniqueName(\"Mi diseño\", _request.OwnNames)", Code, StringComparison.Ordinal);
        Assert.Contains("string.Equals(n.Trim(), name, StringComparison.CurrentCultureIgnoreCase)", Code, StringComparison.Ordinal);
        Assert.Contains("Answer = new SermonDesignAnswer(design == _start ? _request.Design : design);", Code, StringComparison.Ordinal);
        Assert.Contains("ResetButton.Content = $\"↺ Volver a «{request.Design.Name}»\";", Code, StringComparison.Ordinal);
        Assert.Equal("↺ Volver a «X»", string.Format(Presentation.Strings.Textos.DisenoSermon_VolverA, "X"));
        Assert.Equal("Retocado a partir de «X»", string.Format(Presentation.Strings.Textos.DisenoSermon_RetocadoDe, "X"));
    }

    /// <summary>What the window says from its code (the help of «Volver a», the questions on saving) is WPF's.</summary>
    [Fact]
    public void What_the_code_says_is_what_WPF_says()
    {
        Assert.Contains($"ResetButton.ToolTip = \"{Presentation.Strings.Textos.DisenoSermon_VolverAAyuda}\";", Code, StringComparison.Ordinal);
        Assert.Contains(
            $"new TextPromptWindow(\"{Presentation.Strings.Textos.DisenoSermon_GuardarNuevo}\",\n                \"{Presentation.Strings.Textos.DisenoSermon_NombreDelDiseno}\", name)",
            Code.Replace("\r\n", "\n"), StringComparison.Ordinal);
        var taken = SermonDesignEditor.TakenQuestion("{name}").Replace("\r\n", "\n").Replace("\n", "\\n");
        Assert.Contains($"$\"{taken}\"", Code, StringComparison.Ordinal);
        Assert.Contains($"\"{Presentation.Strings.Textos.DisenoSermon_GuardarNuevo}\", MessageBoxButton.YesNoCancel", Code, StringComparison.Ordinal);
        // WPF's three buttons, as Windows writes them in Spanish.
        Assert.Equal(["Sí", "No", "Cancelar"],
            new[] { Presentation.Strings.Textos.DisenoSermon_Si, Presentation.Strings.Textos.DisenoSermon_No,
                Presentation.Strings.Textos.DisenoSermon_Cancelar });
    }

    /// <summary>
    /// The two windows have the same fields, in the same order, with the same
    /// limits and steps (the sliders, the size, the tabs and their order), and
    /// say the same texts.
    /// </summary>
    [Fact]
    public void The_two_windows_have_the_same_fields_in_the_same_order()
    {
        var wpf = Fields(XDocument.Load(WpfPath("SermonDesignWindow.xaml")), "{http://schemas.microsoft.com/winfx/2006/xaml}Name");
        var mac = Fields(XDocument.Load(MacPath("SermonDesignWindow.axaml")), "Name");

        Assert.Equal(wpf.Where(f => !MacPending.Fields.Contains(f)), mac);
    }

    [Fact]
    public void The_two_windows_say_the_same()
    {
        var wpf = Said(XDocument.Load(WpfPath("SermonDesignWindow.xaml")));
        var mac = Said(XDocument.Load(MacPath("SermonDesignWindow.axaml")));

        Assert.Equal(wpf, mac);
    }

    /// <summary>Every named element with its kind and, for the fields with limits, the limits.</summary>
    private static List<string> Fields(XDocument document, XName name) =>
        document.Descendants()
            .Where(e => e.Attribute(name) is not null)
            // The insides of the looks (each program draws them its own way) are not fields.
            .Where(e => !e.Ancestors().Any(a => a.Name.LocalName == "ControlTemplate"))
            .Select(e => string.Join(" ",
                new[] { e.Name.LocalName, (string)e.Attribute(name)! }
                    .Concat(new[]
                        {
                            "Minimum", "Maximum", "Step", "Tag", "Value", "SmallChange", "LargeChange", "TickFrequency",
                            "IsSnapToTickEnabled", "IsChecked", "GroupName", "MaxLength",
                        }
                        .Where(a => e.Attribute(a) is not null)
                        .Select(a => $"{a}={e.Attribute(a)!.Value}"))))
            .ToList();

    /// <summary>The texts of a window, in order (a text from Textos.resx is its Spanish).</summary>
    private static List<string> Said(XDocument document) =>
        document.Descendants()
            .Where(e => e.Name.LocalName != "Setter")
            .SelectMany(e => e.Attributes())
            .Where(a => a.Name.LocalName is "Text" or "Content" or "ToolTip" or "ToolTip.Tip" or "Title")
            .Select(a => KeysText.Unwrap(a.Value))
            .Where(t => t.Any(char.IsLetter) && !t.StartsWith('{'))
            .ToList();

    private static string N(double value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Wpf(string file) => File.ReadAllText(WpfPath(file));

    private static string WpfPath(string file) => Path.Combine(Root, "src", "EcclesiaCast.App", "Views", file);

    private static string MacPath(string file) => Path.Combine(Root, "src", "EcclesiaCast.Desktop", "Views", file);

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
