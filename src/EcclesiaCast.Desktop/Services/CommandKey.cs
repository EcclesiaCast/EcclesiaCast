using Avalonia;
using Avalonia.Input;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop.Services;

/// <summary>
/// The command key of this computer: Ctrl on Windows, ⌘ on a Mac. Every
/// shortcut and every text that names it asks here, so the Mac's can be tried
/// on any computer (<see cref="Simulate"/>) and nothing guesses it twice.
/// </summary>
public static class CommandKey
{
    private static KeyModifiers? _simulated;

    /// <summary>The key that goes with the letter of a shortcut (Ctrl+K, ⌘K).</summary>
    public static KeyModifiers Modifiers =>
        _simulated ?? Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers
        ?? KeyModifiers.Control;

    /// <summary>True on a Mac keyboard, where ⌘ is the command key.</summary>
    public static bool IsMac => Modifiers == KeyModifiers.Meta;

    /// <summary>The system whose key names the texts use.</summary>
    public static PlatformSystem System => IsMac ? PlatformSystem.Mac : PlatformSystem.Windows;

    /// <summary>A text written as Windows says it, as this keyboard says it.</summary>
    public static string Text(string windowsText) => KeyNames.Text(System, windowsText);

    /// <summary>
    /// For tests: until the result is disposed, every window asks for
    /// <paramref name="command"/> as the command key (⌘ is <see cref="KeyModifiers.Meta"/>).
    /// Windows made while it lasts take the Mac's keys and the Mac's texts.
    /// </summary>
    public static IDisposable Simulate(KeyModifiers command)
    {
        var before = _simulated;
        _simulated = command;
        return new Restore(before);
    }

    private sealed class Restore(KeyModifiers? before) : IDisposable
    {
        public void Dispose() => _simulated = before;
    }
}
