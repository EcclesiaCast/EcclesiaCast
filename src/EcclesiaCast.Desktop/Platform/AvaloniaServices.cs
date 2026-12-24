using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Desktop.Services;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Rendering;
using LibVLCSharp.Shared;
using Serilog;
using MediaType = EcclesiaCast.Core.Media.MediaType;

namespace EcclesiaCast.Desktop.Platform;

/// <summary>
/// Whether Ctrl (⌘ on a Mac) is held. Avalonia has no keyboard to ask at any
/// moment, so the operator's window tells it on every key.
/// </summary>
public sealed class AvaloniaKeyboardState : IKeyboardState
{
    private readonly KeyModifiers _command;
    private KeyModifiers _modifiers;

    /// <summary>The command key is ⌘ on the Mac and Ctrl elsewhere.</summary>
    public AvaloniaKeyboardState()
        : this(OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control)
    {
    }

    /// <summary>With the command key given, so the Mac's can be tried on any computer.</summary>
    public AvaloniaKeyboardState(KeyModifiers command) => _command = command;

    /// <summary>The key that counts as «Ctrl»: ⌘ (Meta) on a Mac, Control elsewhere.</summary>
    public KeyModifiers Command => _command;

    public bool IsControlDown => _modifiers.HasFlag(_command);

    /// <summary>
    /// Listens to every key and every press of this window, before its
    /// controls: ⌘+clic on a version is read at the click, even when the key
    /// went down while another program had the focus.
    /// </summary>
    public void Track(TopLevel window)
    {
        window.AddHandler(InputElement.KeyDownEvent, (_, e) => _modifiers = e.KeyModifiers, RoutingStrategies.Tunnel, true);
        window.AddHandler(InputElement.KeyUpEvent, (_, e) => _modifiers = e.KeyModifiers, RoutingStrategies.Tunnel, true);
        window.AddHandler(InputElement.PointerPressedEvent, (_, e) => _modifiers = e.KeyModifiers, RoutingStrategies.Tunnel, true);
        window.AddHandler(InputElement.PointerReleasedEvent, (_, e) => _modifiers = e.KeyModifiers, RoutingStrategies.Tunnel, true);
    }
}

/// <summary>
/// The filter of a list, which in WPF its view applies by itself. Avalonia
/// has no such view: the filter is kept here, and a screen that shows the
/// list asks for it (<see cref="Visible{T}"/>) and hears when it changes.
/// </summary>
public sealed class AvaloniaListFilter : IListFilter
{
    private readonly ConditionalWeakTable<object, Func<object?, bool>> _filters = new();

    public event EventHandler<object>? Changed;

    public void Apply<T>(ObservableCollection<T> list, Func<T, bool>? filter)
    {
        if (filter is null)
            _filters.Remove(list);
        else
            _filters.AddOrUpdate(list, item => item is T typed && filter(typed));
        Changed?.Invoke(this, list);
    }

    /// <summary>The items of <paramref name="list"/> the filter lets through.</summary>
    public IEnumerable<T> Visible<T>(ObservableCollection<T> list) =>
        _filters.TryGetValue(list, out var filter) ? list.Where(item => filter(item)) : list;
}

/// <summary>How the words of a slide are cut into slides: the shared count, with Avalonia's letters.</summary>
public sealed class AvaloniaTextMeasurer : ITextMeasurer
{
    public IReadOnlyList<(string Main, string? Secondary)> SplitToFit(
        SlideContent slide, Func<string, string>? label = null, Func<string, string>? secondaryLabel = null,
        int maxParts = 6, SlideCanvas? canvas = null) =>
        SlideTextFit.SplitToFit(AvaloniaTextMetrics.Current, slide, label, secondaryLabel, maxParts, canvas);
}

/// <summary>Pictures for the screens, as Avalonia bitmaps.</summary>
public sealed class AvaloniaImageFactory : IImageFactory
{
    public object? FromFile(string path, int? decodeWidth = null)
    {
        try
        {
            using var stream = File.OpenRead(path);
            return decodeWidth is { } width ? Bitmap.DecodeToWidth(stream, width) : new Bitmap(stream);
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo leer la imagen {Path}", path);
            return null;
        }
    }

    public object? FromBytes(byte[] bytes, int? decodeWidth = null)
    {
        try
        {
            using var stream = new MemoryStream(bytes);
            return decodeWidth is { } width ? Bitmap.DecodeToWidth(stream, width) : new Bitmap(stream);
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "No se pudo leer una imagen");
            return null;
        }
    }

    public (int Width, int Height)? ReadSize(byte[] bytes) =>
        FromBytes(bytes) is Bitmap bitmap ? (bitmap.PixelSize.Width, bitmap.PixelSize.Height) : null;
}

/// <summary>
/// The small pictures of the media cards. The test program shows no cards,
/// so it makes none (the library keeps working without them) and it never
/// sweeps the folder: a library brought from Windows keeps its own.
/// </summary>
public sealed class AvaloniaThumbnailer(IPlatformPaths paths) : IThumbnailer
{
    public string Directory => Path.Combine(paths.DataFolder, "thumbnails");

    public string? Create(string sourcePath, MediaType type, LibVLC? videoEngine) => null;

    public void Delete(string? thumbnailPath)
    {
    }

    public void DeleteOrphans(IEnumerable<string?> referenced)
    {
    }
}

/// <summary>
/// Text to the clipboard, through the window in front or the operator's one.
/// As on WPF, it returns once the text is there, and throws when it could not
/// be put: whoever copies says so to the operator.
/// </summary>
public sealed class AvaloniaClipboardText : IClipboardText
{
    public TopLevel? Window { get; set; }

    public void SetText(string text)
    {
        var clipboard = (Window ?? Modal.Owner)?.Clipboard
            ?? throw new InvalidOperationException("No hay una ventana desde donde usar el portapapeles.");
        AvaloniaDialogs.Wait(Copy(clipboard, text));
    }

    private static async Task<bool> Copy(IClipboard clipboard, string text)
    {
        await clipboard.SetTextAsync(text);
        return true;
    }
}

/// <summary>Opens addresses and folders with what the system has for them.</summary>
public sealed class DesktopShell : IShell
{
    public void OpenUrl(string url) => Open(url);

    public void OpenFolder(string folder) => Open(folder);

    public void ShowInFolder(string file)
    {
        if (OperatingSystem.IsMacOS())
            Run("/usr/bin/open", "-R", file);
        else
            Open(Path.GetDirectoryName(file) ?? file);
    }

    private static void Open(string target)
    {
        if (OperatingSystem.IsMacOS())
            Run("/usr/bin/open", target);
        else
            Run(target);
    }

    private static void Run(string program, params string[] arguments)
    {
        try
        {
            var info = new ProcessStartInfo(program) { UseShellExecute = arguments.Length == 0 };
            foreach (var argument in arguments)
                info.ArgumentList.Add(argument);
            Process.Start(info)?.Dispose();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo abrir {Program}", program);
        }
    }
}

/// <summary>
/// What the Avalonia program has. The functions that live in WPF windows
/// (capturing a window, PowerPoint, the media keys, «Seguir la canción») are
/// not here yet, on a Mac or anywhere: their buttons stay hidden instead of
/// failing. The web panel (batch 28r) and YouTube over the internet (28s) are
/// where the project of the system brings a browser
/// (<see cref="SystemParts.Web"/>). yt-dlp is
/// (batch 24b): where this system has its helpers (<see cref="Presentation.Services.HelperTools"/>),
/// 🔗, «Descargar para uso local», 💾 and YouTube in Música are offered.
/// The updates are on the Mac (batch 25, <see cref="Services.MacUpdates"/>) and
/// where the system brings what starts an installer
/// (<see cref="Services.InstallerUpdates"/>).
/// </summary>
public sealed class AvaloniaPlatformInfo(SystemParts? parts = null) : IPlatformInfo
{
    public PlatformSystem System => OperatingSystem.IsMacOS() ? PlatformSystem.Mac : PlatformSystem.Windows;

    public bool IsAvailable(Feature feature) => feature switch
    {
        Feature.YouTubeTools => Presentation.Services.HelperTools.Current is not null,
        Feature.Updates => OperatingSystem.IsMacOS() || parts?.Installer is not null,
        Feature.WebPanel or Feature.YouTubeLive or Feature.YouTubeBrowser => parts?.Web is not null,
        Feature.PowerPoint => parts?.Decks is not null,
        Feature.NowPlaying => parts?.NowPlaying is not null,
        Feature.WindowCapture => parts?.WindowCapture is not null,
        Feature.FollowSong => parts?.Listening is not null,
        Feature.PreviewBeforeProject or Feature.StreamBoxes or Feature.FloatingOutput
            or Feature.SpellCheck => true,
        _ => false,
    };
}

/// <summary>A Mac has no installer that leaves a choice behind.</summary>
public sealed class NoInstallerSettings : IInstallerSettings
{
    public string? ReadChoice(string valueName) => null;
}

/// <summary>The browser this system brings for the web panel, or none.</summary>
public sealed class AvaloniaWebEngine(IWebBrowserFactory? browser) : IWebEngine
{
    public bool IsRuntimeAvailable() => browser?.IsRuntimeAvailable() == true;

    public bool ShowPointer
    {
        get => Services.WebLiveFeed.ShowPointer;
        set => Services.WebLiveFeed.ShowPointer = value;
    }
}
