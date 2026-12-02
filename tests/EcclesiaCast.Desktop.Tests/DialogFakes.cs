using EcclesiaCast.Core.Abstractions;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop.Tests;

internal sealed class MemorySettings : ISettingsStore
{
    private readonly Dictionary<string, string> _values = [];

    public string? Get(string key) => _values.GetValueOrDefault(key);

    public void Set(string key, string value) => _values[key] = value;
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
