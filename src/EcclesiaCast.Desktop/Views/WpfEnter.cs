using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace EcclesiaCast.Desktop.Views;

/// <summary>
/// Keeps Enter doing what it does in WPF in a window with no default button:
/// WPF's boxes, options and closed lists do nothing with it, while Avalonia's
/// would tick them or open them.
/// </summary>
internal static class WpfEnter
{
    public static void IgnoredByTogglesAndLists(Window window) =>
        window.AddHandler(InputElement.KeyDownEvent, Swallow, RoutingStrategies.Tunnel);

    private static void Swallow(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        if (e.Source is CheckBox or RadioButton or ComboBox { IsDropDownOpen: false })
            e.Handled = true;
    }
}
