using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Core.Remote;
using EcclesiaCast.Presentation.Platform;
using EcclesiaCast.Presentation.Remote;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// Backs «Transmisión → Estilos de la transmisión…»: the design of each of the
/// three layers of the stream. The operator works on a draft; nothing is written
/// until <see cref="Save"/>, and closing without saving puts the stream back on
/// what was saved when the window opened. The window only fills its controls
/// from <see cref="Current"/> and <see cref="Readout"/> and hands them back to
/// <see cref="Edit"/>.
/// </summary>
public sealed class BroadcastStyleViewModel
{
    /// <summary>The layers, in the order they are written.</summary>
    private static readonly OutputChannel[] Channels =
        [OutputChannel.Bible, OutputChannel.Songs, OutputChannel.Announcements];

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>What «Elegir archivo…» lets through: pictures and videos.</summary>
    public static readonly OpenFileRequest BackgroundRequest = new(
        "Fondo de la transmisión",
        [new FileFilter("Imágenes y videos",
            ["*.jpg", "*.jpeg", "*.png", "*.gif", "*.webp", "*.bmp", "*.mp4", "*.m4v", "*.webm", "*.mov"])]);

    public const string BrowserNote =
        "En la Mac no hay vista previa dentro del programa. «Ver en el navegador» abre la página de "
        + "esta capa como la recibe OBS: muestra lo que está en pantalla con el diseño guardado, así "
        + "que los cambios se ven ahí después de «Guardar».";

    public const string StreamOffNote =
        "En la Mac no hay vista previa dentro del programa. Para ver esta capa en el navegador, "
        + "prendé la transmisión con Transmisión → Salida para OBS o vMix… y volvé a abrir esta ventana.";

    private readonly ISettingsStore _settings;
    private readonly IColorPicker _colorPicker;
    private readonly IDialogs _dialogs;
    private readonly IShell _shell;
    private readonly IRemoteAccess? _stream;
    private readonly List<string> _fonts;

    /// <summary>What was saved when the window opened. The stream shows the draft while editing, and goes back to this on Cancelar.</summary>
    private readonly BroadcastStyles _saved = BroadcastStyleSettings.Current;
    private BroadcastStyles _draft = BroadcastStyleSettings.Current;
    private bool _wasSaved;

    /// <param name="stream">The server of the stream when it is on; null when it is off.</param>
    public BroadcastStyleViewModel(
        ISettingsStore settings, IColorPicker colorPicker, IFontCatalog fonts, IDialogs dialogs, IShell shell,
        IRemoteAccess? stream = null)
    {
        _settings = settings;
        _colorPicker = colorPicker;
        _dialogs = dialogs;
        _shell = shell;
        _stream = stream;
        _fonts = fonts.InstalledFamilies().ToList();
    }

    /// <summary>The layer that is open.</summary>
    public OutputChannel Channel { get; set; } = OutputChannel.Bible;

    /// <summary>The style of the open layer, as drafted.</summary>
    public BroadcastStyle Current => _draft.For(Channel);

    /// <summary>The fonts of «Tipografía»: the installed ones, plus any a layer uses that is not installed.</summary>
    public IReadOnlyList<string> Fonts => _fonts;

    /// <summary>
    /// Puts the font of the open layer first in <see cref="Fonts"/> when it is
    /// not installed, so the list can show it. True when the list changed.
    /// </summary>
    public bool ListCurrentFont()
    {
        if (_fonts.Contains(Current.FontFamily))
            return false;

        _fonts.Insert(0, Current.FontFamily);
        return true;
    }

    /// <summary>A layer that already has its own box opens «Configuración extra del recuadro».</summary>
    public bool OpensBoxPanel => Current.Box != BroadcastBox.Auto;

    /// <summary>The title that opens and closes the extra settings of the box.</summary>
    public static string BoxToggleText(bool open) => (open ? "▾" : "▸") + "  Configuración extra del recuadro";

    /// <summary>What the controls show besides the style itself: readouts and which rows are seen.</summary>
    public BroadcastStyleReadout Readout()
    {
        var s = Current;
        return new BroadcastStyleReadout
        {
            Size = ((int)s.FontSize).ToString(),
            Opacity = s.PlateOpacity + " %",
            EdgeGradient = s.EdgeGradientIntensity + " %",
            EdgeGradientEnabled = s.EdgeGradient,
            Width = s.WidthPercent + " %",
            Margin = s.MarginPercent + " %",
            LabelSize = s.LabelSize + " %",
            BoxAngle = s.BoxAngle + "°",
            BoxBorder = s.BoxBorderWidth.ToString(),
            BoxRadius = s.BoxRadius.ToString(),
            BoxPadding = s.BoxPadding + " %",
            BoxBlur = s.BoxBlur.ToString(),
            ShowsBoxOptions = s.Box != BroadcastBox.Auto,
            ShowsBoxAngle = s.Box == BroadcastBox.Gradient,
            ShowsBoxBorderColor = s.BoxBorderWidth > 0,
            ControlsEnabled = !s.FollowProjector,
            ShowsBackgroundColor = s.Background == BroadcastBackground.Color,
            ShowsBackgroundFile = s.Background == BroadcastBackground.File,
            BackgroundFileName = string.IsNullOrEmpty(s.BackgroundFile) ? "Ninguno" : Path.GetFileName(s.BackgroundFile),
        };
    }

    /// <summary>Whether the open layer wears <paramref name="preset"/>: none is marked once it has been touched up.</summary>
    public bool Wears(BroadcastPreset preset) => preset.Matches(Current);

    /// <summary>
    /// The look of the open layer is the one the controls describe (clamped to what is allowed).
    /// <paramref name="fileChosen"/> says the operator just chose «Imagen o video…»: with no
    /// file yet one is asked for right away, and if none is picked the background goes back
    /// to transparent. True when that happened, so the controls show «Transparente» again.
    /// </summary>
    public bool Edit(BroadcastStyle fromControls, bool fileChosen = false)
    {
        _draft = _draft.With(Channel, fromControls.Clamp());
        if (!fileChosen || !string.IsNullOrEmpty(Current.BackgroundFile) || AskForBackground())
            return false;

        ClearBackground();
        return true;
    }

    /// <summary>The operator picked a ready-made look: it is applied over the open layer.</summary>
    public void ApplyPreset(BroadcastPreset preset) => _draft = _draft.With(Channel, preset.ApplyTo(Current));

    /// <summary>The open layer goes back to the factory design.</summary>
    public void ResetToDefaults() => _draft = _draft.With(Channel, BroadcastStyle.Default(Channel));

    /// <summary>«Elegir archivo…»: asks for the picture or video of the background. True when one was chosen.</summary>
    public bool AskForBackground()
    {
        if (_dialogs.OpenFile(BackgroundRequest) is not { } path)
            return false;

        SetBackgroundFile(path);
        return true;
    }

    /// <summary>The operator chose a picture or video for the background.</summary>
    public void SetBackgroundFile(string path) =>
        _draft = _draft.With(Channel, Current with { BackgroundFile = path, Background = BroadcastBackground.File });

    /// <summary>No file was picked after asking for «Imagen o video…»: the background goes back to transparent.</summary>
    public void ClearBackground() =>
        _draft = _draft.With(Channel, Current with { Background = BroadcastBackground.None });

    /// <summary>
    /// Opens the colour picker on one of the colours of the open layer
    /// («Text», «Accent», «Plate», «BoxBorder»; anything else is the background colour)
    /// and keeps the one chosen. False when the operator cancelled.
    /// </summary>
    public bool PickColor(string which)
    {
        var s = Current;
        var current = which switch
        {
            "Text" => s.TextColor,
            "Accent" => s.AccentColor,
            "Plate" => s.PlateColor,
            "BoxBorder" => s.BoxBorderColor,
            _ => s.BackgroundColor,
        };

        var picked = _colorPicker.Pick(current);
        if (picked is null)
            return false;

        _draft = _draft.With(Channel, (which switch
        {
            "Text" => s with { TextColor = picked },
            "Accent" => s with { AccentColor = picked },
            "Plate" => s with { PlateColor = picked },
            "BoxBorder" => s with { BoxBorderColor = picked },
            _ => s with { BackgroundColor = picked },
        }).Clamp());
        return true;
    }

    /// <summary>Writes the layers that changed since the window opened, and applies them to the stream.</summary>
    public void Save()
    {
        foreach (var channel in Channels)
        {
            // The stream already shows the draft, so it is compared with what was saved.
            if (_draft.For(channel) != _saved.For(channel))
                BroadcastStyleSettings.Set(channel, _draft.For(channel), _settings);
        }

        _wasSaved = true;
    }

    /// <summary>The window closed: if it was not saved, the stream goes back to what was saved.</summary>
    public void Closed()
    {
        if (!_wasSaved)
            BroadcastStyleSettings.Preview(_saved);
    }

    // ── Preview ──────────────────────────────────────────────────

    /// <summary>The text the preview shows on the open layer, with its label.</summary>
    public (string Main, string Label) Sample() => Channel switch
    {
        OutputChannel.Songs => ("Santo, santo, santo, Señor omnipotente", "CORO"),
        OutputChannel.Announcements => ("Reunión de jóvenes · Sábado 19 h", string.Empty),
        _ => ("Porque de tal manera amó Dios al mundo, que ha dado á su Hijo unigénito, para que todo aquel que en él cree, no se pierda, mas tenga vida eterna.",
            "JUAN 3:16 · RV1909"),
    };

    /// <summary>
    /// What draws the open style on the page of the stream, with the sample text of its
    /// layer: a call to the page's <c>paint</c>. <paramref name="backgroundUrl"/> is where
    /// the preview can load the background file from (null when it has none to load).
    /// </summary>
    public string PreviewScript(Func<BroadcastStyle, string?> backgroundUrl)
    {
        var style = Current.Clamp();
        var (main, label) = Sample();

        var output = new JsonObject
        {
            ["showText"] = true,
            ["mainText"] = main,
            ["secondaryText"] = string.Empty,
            ["caption"] = string.Empty,
            ["label"] = label,
            ["blank"] = false,
            ["mainMarks"] = new JsonArray(),
            ["secondaryMarks"] = new JsonArray(),
            // What the projector would give when the layer follows it.
            ["fontFamily"] = "Segoe UI",
            ["fontSize"] = 54,
            ["bold"] = true,
            ["italic"] = false,
            ["color"] = "#FFFFFF",
            ["outlineColor"] = "#000000",
            ["outlineWidth"] = 2,
            ["alignH"] = "center",
            ["alignV"] = "bottom",
        };

        if (!style.FollowProjector)
        {
            var node = JsonSerializer.SerializeToNode(style, Json)!.AsObject();
            node["backgroundFile"] = Path.GetFileName(style.BackgroundFile);
            node["backgroundUrl"] = backgroundUrl(style);
            output["style"] = node;
        }

        return "paint(" + output.ToJsonString(Json) + ");";
    }

    /// <summary>Whether «Ver en el navegador» can open the page of the layer: the stream is on.</summary>
    public bool CanOpenInBrowser => _stream is not null;

    /// <summary>What the Mac shows where Windows has the preview.</summary>
    public string PreviewNote => CanOpenInBrowser ? BrowserNote : StreamOffNote;

    /// <summary>«Ver en el navegador»: the page OBS loads for the open layer.</summary>
    public void OpenInBrowser()
    {
        if (_stream is not null)
            _shell.OpenUrl(_stream.BroadcastAddressFor(Channel));
    }
}

/// <summary>What the controls of the styles window show besides the style: readouts and which rows are seen.</summary>
public sealed record BroadcastStyleReadout
{
    public required string Size { get; init; }
    public required string Opacity { get; init; }
    public required string EdgeGradient { get; init; }
    public required bool EdgeGradientEnabled { get; init; }
    public required string Width { get; init; }
    public required string Margin { get; init; }
    public required string LabelSize { get; init; }
    public required string BoxAngle { get; init; }
    public required string BoxBorder { get; init; }
    public required string BoxRadius { get; init; }
    public required string BoxPadding { get; init; }
    public required string BoxBlur { get; init; }
    public required bool ShowsBoxOptions { get; init; }
    public required bool ShowsBoxAngle { get; init; }
    public required bool ShowsBoxBorderColor { get; init; }

    /// <summary>False while the layer follows the projector: the rest is off and dimmed.</summary>
    public required bool ControlsEnabled { get; init; }

    public required bool ShowsBackgroundColor { get; init; }
    public required bool ShowsBackgroundFile { get; init; }

    /// <summary>The name of the background file, or «Ninguno».</summary>
    public required string BackgroundFileName { get; init; }
}
