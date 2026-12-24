using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;
using Avalonia.Platform;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// Clicks whose double click does not hang on the clock (review of batch 28k).
/// Avalonia counts a second press as a double click when it comes within the
/// double click time of the first, measured with the stamps of the presses;
/// the headless window stamps them with a real stopwatch, so in a full run
/// with the computer busy the second click of a test came «too late» and was
/// a single one. Here the second press of a double click carries the stamp
/// of the first, however long the test took between them.
/// </summary>
internal static class TestMouse
{
    /// <summary>The stamp of the last click of each window, for the second press of a double click.</summary>
    private static readonly ConditionalWeakTable<ITopLevelImpl, StrongBox<ulong>> LastClick = new();

    /// <summary>
    /// A click, exactly as <c>MouseDown</c> and <c>MouseUp</c> of
    /// Avalonia.Headless give it; its stamp is kept for <see cref="ClickAgain"/>.
    /// </summary>
    public static void Click(TopLevel root, Point at, MouseButton button = MouseButton.Left,
        RawInputModifiers keys = RawInputModifiers.None)
    {
        // The press's own stamp, not the time after it: what the press does (open
        // a chapter) took longer than a double click with the computer busy.
        ulong? stamp = null;
        void Note(object? sender, PointerPressedEventArgs e) => stamp ??= e.Timestamp;
        root.AddHandler(InputElement.PointerPressedEvent, Note, RoutingStrategies.Tunnel, handledEventsToo: true);
        root.MouseDown(at, button, keys);
        root.RemoveHandler(InputElement.PointerPressedEvent, Note);

        LastClick.AddOrUpdate(root.PlatformImpl!, new StrongBox<ulong>(stamp ?? Now(root)));
        root.MouseUp(at, button, keys);
    }

    /// <summary>
    /// The second press of a double click whose first was the last
    /// <see cref="Click"/> on this window: stamped as if it came right after it.
    /// </summary>
    public static void ClickAgain(TopLevel root, Point at, MouseButton button = MouseButton.Left)
    {
        var stamp = LastClick.TryGetValue(root.PlatformImpl!, out var last)
            ? last.Value
            : throw new InvalidOperationException("ClickAgain needs a Click first.");
        var (down, up) = button switch
        {
            MouseButton.Right => (RawPointerEventType.RightButtonDown, RawPointerEventType.RightButtonUp),
            MouseButton.Middle => (RawPointerEventType.MiddleButtonDown, RawPointerEventType.MiddleButtonUp),
            _ => (RawPointerEventType.LeftButtonDown, RawPointerEventType.LeftButtonUp),
        };
        foreach (var type in new[] { down, up })
        {
            // As Avalonia.Headless does before each of its presses: the jobs
            // run and the frame is drawn, so the press finds what is on screen.
            ScreenBenchTests.Settle();
            Send(root, type, at, stamp);
        }
    }

    /// <summary>Two presses, the second with the stamp of the first: always a double click.</summary>
    public static void DoubleClick(TopLevel root, Point at, MouseButton button = MouseButton.Left)
    {
        Click(root, at, button);
        ClickAgain(root, at, button);
    }

    /// <summary>
    /// A press with a stamp of our own. The window's input and the press's
    /// constructor are left out of Avalonia's reference assemblies: both are
    /// reached at run time, as the headless window itself sends them.
    /// </summary>
    private static void Send(TopLevel root, RawPointerEventType type, Point at, ulong stamp)
    {
        var impl = root.PlatformImpl!;
        var input = (Delegate)Read(impl, "Input");
        input.DynamicInvoke(Activator.CreateInstance(typeof(RawPointerEventArgs),
            Read(impl, "MouseDevice"), stamp, Read(impl, "InputRoot"), type, at, RawInputModifiers.None));
    }

    /// <summary>The stopwatch of the headless window, the same one its own presses are stamped with.</summary>
    private static ulong Now(TopLevel root) => (ulong)Read(root.PlatformImpl!, "Timestamp");

    /// <summary>The headless window keeps its mouse, its root, its input and its stopwatch in properties of an internal type.</summary>
    private static object Read(ITopLevelImpl impl, string name) =>
        impl.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(impl)
        ?? throw new InvalidOperationException($"The headless window has no {name}.");
}
