using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// Keeps Enter doing what it does in WPF: boxes, options and closed lists do
/// nothing with it there, while Avalonia's would tick them or open them.
/// </summary>
internal static class WpfEnter
{
    public static void IgnoredByTogglesAndLists(Window window) =>
        window.AddHandler(InputElement.KeyDownEvent, Swallow, RoutingStrategies.Tunnel);

    /// <summary>
    /// The same in a window with a default button: from a box, an option or a
    /// closed list Enter goes to it, as in WPF, instead of being kept there.
    /// </summary>
    public static void ReachesTheDefaultButton(Window window, Action pressDefault) =>
        window.AddHandler(
            InputElement.KeyDownEvent,
            (_, e) =>
            {
                if (!IsEnterOnToggleOrList(e))
                    return;

                e.Handled = true;
                pressDefault();
            },
            RoutingStrategies.Tunnel);

    private static void Swallow(object? sender, KeyEventArgs e)
    {
        if (IsEnterOnToggleOrList(e))
            e.Handled = true;
    }

    /// <summary>
    /// Any button that stays pressed (a tick, an option, a pill like «Negrita»
    /// or «Ajuste fino»): in WPF only a plain button takes Enter.
    /// </summary>
    private static bool IsEnterOnToggleOrList(KeyEventArgs e) =>
        e.Key == Key.Enter && e.Source is ToggleButton or ComboBox { IsDropDownOpen: false };
}
