using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop.Tests;

internal sealed class MemorySettings : ISettingsStore
{
    private readonly Dictionary<string, string> _values = [];

    public string? Get(string key) => _values.GetValueOrDefault(key);

    public void Set(string key, string value) => _values[key] = value;
}

/// <summary>
/// Answers every question «yes» (the last button) or «no» (the first) and
/// writes down the titles. Set while it lives, as <c>PlatformServices.Notices</c>.
/// </summary>
internal sealed class AnsweringNotices : INotices, IDisposable
{
    private readonly INotices? _before = PlatformServices.Notices;
    private readonly bool _yes;

    public AnsweringNotices(bool yes)
    {
        _yes = yes;
        PlatformServices.Notices = this;
    }

    public List<string?> Titles { get; } = [];

    public int Ask(string message, string? title, NoticeKind kind, IReadOnlyList<string> buttons,
        int defaultIndex, int cancelIndex, bool destructive)
    {
        Titles.Add(title);
        return _yes ? buttons.Count - 1 : 0;
    }

    public void Dispose() => PlatformServices.Notices = _before;
}

/// <summary>A clipboard that keeps what was copied, or fails as one taken by another program.</summary>
internal sealed class RecordingClipboard(bool fails = false) : IClipboardText
{
    public List<string> Copied { get; } = [];

    public void SetText(string text)
    {
        if (fails)
            throw new InvalidOperationException("El portapapeles está tomado");
        Copied.Add(text);
    }
}

/// <summary>The system each test says, with every function.</summary>
internal sealed class OnSystem(PlatformSystem system) : IPlatformInfo
{
    public PlatformSystem System => system;

    public bool IsAvailable(Feature feature) => true;
}

/// <summary>Windows with every function but one.</summary>
internal sealed class WithoutFeature(Feature missing) : IPlatformInfo
{
    public PlatformSystem System => PlatformSystem.Windows;

    public bool IsAvailable(Feature feature) => feature != missing;
}

/// <summary>A shell that only writes down what it was asked to open.</summary>
internal sealed class RecordingShell : IShell
{
    public List<string> Opened { get; } = [];

    public void OpenUrl(string url) => Opened.Add(url);

    public void OpenFolder(string folder) => Opened.Add(folder);

    public void ShowInFolder(string file) => Opened.Add(file);
}

/// <summary>A colour picker that answers what the test says (null: cancelled) and writes down what it was opened on.</summary>
internal sealed class FakeColorPicker : EcclesiaCast.Presentation.Services.IColorPicker
{
    public string? Answer { get; set; }

    public string? AskedWith { get; private set; }

    public string Transparent => "transparent";

    public string? Pick(string? currentHex, bool allowTransparent = false)
    {
        AskedWith = currentHex;
        return Answer;
    }
}

/// <summary>A timer that only fires when the test says so.</summary>
internal sealed class HandTimer : IUiTimer
{
    public TimeSpan Interval { get; set; }

    public bool IsEnabled { get; private set; }

    public event EventHandler? Tick;

    public void Start() => IsEnabled = true;

    public void Stop() => IsEnabled = false;

    public void Fire() => Tick?.Invoke(this, EventArgs.Empty);
}

/// <summary>Makes <see cref="HandTimer"/>s and keeps them, for the test to fire.</summary>
internal sealed class HandTimers : IUiTimerFactory
{
    public List<HandTimer> Made { get; } = [];

    public IUiTimer Create(TimeSpan interval)
    {
        var timer = new HandTimer { Interval = interval };
        Made.Add(timer);
        return timer;
    }
}
