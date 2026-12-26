using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>The right-click menus from the keyboard, as WPF opens them on its own.</summary>
internal static class KeyboardContextMenu
{
    /// <summary>
    /// Adds Shift+F10 to the keys that ask for a menu: Avalonia only has the
    /// «Menú» key, and every menu of the program answers to that list.
    /// </summary>
    public static void AddShiftF10(Application app)
    {
        if (app.PlatformSettings?.HotkeyConfiguration.OpenContextMenu is { } keys
            && !keys.Any(k => k.Key == Key.F10 && k.KeyModifiers == KeyModifiers.Shift))
            keys.Add(new KeyGesture(Key.F10, KeyModifiers.Shift));
    }

    /// <summary>
    /// For a list whose menu belongs to what is inside each row: the keys ask
    /// the row that has the focus, and the question only travels up from
    /// there, so it is passed on to the one with the menu. A click comes from
    /// inside the row and needs nothing.
    /// </summary>
    public static void ForRows(ListBox list) =>
        list.AddHandler(Control.ContextRequestedEvent, OnRowAsked);

    private static void OnRowAsked(object? sender, ContextRequestedEventArgs e)
    {
        if (e.Source is not ListBoxItem row || e.TryGetPosition(row, out _))
            return;

        var owner = row.GetVisualDescendants().OfType<Control>()
            .FirstOrDefault(c => c.ContextMenu is not null && c.IsEffectivelyVisible);
        if (owner is null)
            return;

        e.Handled = true;
        owner.RaiseEvent(new ContextRequestedEventArgs());
    }
}
