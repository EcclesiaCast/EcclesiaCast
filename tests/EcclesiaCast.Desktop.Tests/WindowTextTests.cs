using System.Xml.Linq;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// The windows of batch 16 say what the WPF ones say: every text written in a
/// WPF window is also written in its Avalonia pair. A text changed on one
/// side only fails here.
/// </summary>
public sealed class WindowTextTests
{
    private static readonly string[] Says = ["Text", "Content", "ToolTip", "Tip", "ToolTip.Tip", "Title"];

    [Theory]
    // No spelling checker on this side yet (phase 5 of the plan).
    [InlineData("SongEditorWindow", "Las palabras dudosas se subrayan en rojo")]
    [InlineData("BibleImportWindow")]
    [InlineData("BiblePackageWindow")]
    // It names the system's notepad: BibleFormatHelpViewModel.
    [InlineData("BibleFormatHelpWindow", "para abrirlo con el Bloc de notas")]
    [InlineData("GlobalSearchWindow")]
    [InlineData("TrashWindow")]
    // It names the system's file browser: SongImportViewModel.OpenFolderText.
    [InlineData("SongImportWindow", "Abrir la carpeta en el Explorador")]
    // The line under the search box depends on the system: WebSongSearchViewModel.Hint.
    [InlineData("WebSongSearchWindow", "una frase de la letra o el número de un himno y apretá Enter")]
    // The texts of the sound and of the keys name the system: SettingsViewModel.
    [InlineData("SettingsWindow", "Si no suena nada después de cambiar", "Dale una tecla a lo que usás seguido")]
    // The note of the network names the system: RemoteControlViewModel.NetworkNote.
    [InlineData("RemoteControlWindow", "La primera vez, Windows puede preguntar")]
    // The Mac has no preview inside the window (WebView2), so neither «Ver cómo queda»
    // nor the sets showing themselves there (MissingOnMac, Falta.Transmision.*).
    [InlineData("BroadcastStyleWindow", "Vista previa (sobre una cámara de ejemplo)", "la vista previa", "Ver cómo queda")]
    // The Multivista of the Mac has no stream cell yet (MissingOnMac, Falta.Transmision.*):
    // its title names two views and the cell of OBS, with its help, is not there.
    [InlineData("MultiviewWindow", "Multivista · público, escenario y transmisión", "TRANSMISIÓN · OBS",
        "Lo que sale en OBS o vMix")]
    public void The_avalonia_window_says_what_the_wpf_one_says(string window, params string[] movedToTheViewModel)
    {
        var wpf = Texts(Path.Combine("src", "EcclesiaCast.App", "Views", window + ".xaml"));
        var avalonia = Texts(Path.Combine("src", "EcclesiaCast.Desktop", "Views", window + ".axaml"))
            .ToHashSet();

        Assert.NotEmpty(wpf);
        var missing = wpf
            .Where(text => !avalonia.Contains(text))
            .Where(text => !movedToTheViewModel.Any(text.Contains))
            .Where(text => !MacPending.Has(text))
            .ToList();

        Assert.True(missing.Count == 0, "Faltan en Avalonia:\n" + string.Join("\n", missing));
    }

    /// <summary>
    /// A button with only a drawing (the theme's *Sign) says nothing to the
    /// screen reader (VoiceOver) unless it has a name: every button of the
    /// Mac screens has a text or AutomationProperties.Name.
    /// </summary>
    [Fact]
    public void No_avalonia_button_is_left_without_a_text_or_a_name()
    {
        var desktop = Path.Combine(Root, "src", "EcclesiaCast.Desktop");
        var files = Directory.GetFiles(Path.Combine(desktop, "Views"), "*.axaml")
            .Concat(Directory.GetFiles(Path.Combine(desktop, "Controls"), "*.axaml"));
        var mute = new List<string>();
        foreach (var file in files)
        {
            var document = XDocument.Load(file, LoadOptions.SetLineInfo);
            mute.AddRange(document.Descendants()
                .Where(e => e.Name.LocalName is "Button" or "ToggleButton" or "RepeatButton" or "SplitButton" or "DropDownButton")
                .Where(button => !Speaks(button))
                .Select(button => $"{Path.GetFileName(file)}, renglón {((System.Xml.IXmlLineInfo)button).LineNumber}"));
        }

        Assert.NotEmpty(files);
        Assert.True(mute.Count == 0, "Botones sin texto ni nombre:\n" + string.Join("\n", mute));
    }

    /// <summary>Buttons whose text the window writes from the code.</summary>
    private static readonly string[] TextFromTheCode =
    [
        "OpenFolderButton", // SongImportWindow: SongImportViewModel.OpenFolderText, it names the system.
    ];

    private static bool Speaks(XElement button) =>
        button.Attributes().Any(a => a.Name.LocalName is "Content" or "AutomationProperties.Name"
                                     && !string.IsNullOrWhiteSpace(a.Value))
        || TextFromTheCode.Contains(button.Attribute("Name")?.Value)
        // A text written there, or a TextBlock with a name that the code fills.
        || button.Descendants().Any(e => e.Name.LocalName is "TextBlock" or "Run" or "AccessText"
                                         && (!string.IsNullOrWhiteSpace(e.Attribute("Text")?.Value ?? e.Value)
                                             || e.Attribute("Name") is not null));

    /// <summary>The texts written in a window, as attributes or inside an element.</summary>
    private static List<string> Texts(string relativePath)
    {
        var document = XDocument.Load(Path.Combine(Root, relativePath));
        var attributes = document.Descendants()
            // A Setter gives a property its value; what it says is not a text of the window.
            .Where(e => e.Name.LocalName != "Setter")
            .SelectMany(e => e.Attributes())
            .Where(a => Says.Contains(a.Name.LocalName))
            .Select(a => KeysText.Unwrap(a.Value));
        var inside = document.Descendants()
            .Where(e => !e.HasElements && e.Name.LocalName is "TextBlock" or "Run" or "TextBox")
            .Select(e => e.Value);

        return attributes.Concat(inside)
            .Select(text => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))
            .Select(WithoutDrawnSign)
            .Where(text => !text.StartsWith('{') && text.Any(char.IsLetter))
            .Distinct()
            .ToList();
    }

    /// <summary>
    /// The signs the Mac draws (the theme's *Sign drawings) go apart from the
    /// text there: «📋 Copiar…» in WPF is a drawing and «Copiar…» in Avalonia.
    /// </summary>
    private static readonly string[] DrawnSigns = ["📋", "📂", "🗑", "✏", "🔇", "📑", "🎨"];

    private static string WithoutDrawnSign(string text)
    {
        foreach (var sign in DrawnSigns)
        {
            if (text.StartsWith(sign + " ", StringComparison.Ordinal))
                return text[(sign.Length + 1)..];
        }
        return text;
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
