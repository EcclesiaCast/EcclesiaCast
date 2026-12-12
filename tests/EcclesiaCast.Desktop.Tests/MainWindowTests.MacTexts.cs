using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using EcclesiaCast.Presentation.Platform;

namespace EcclesiaCast.Desktop.Tests;

/// <summary>
/// What the window really shows once it is made (tanda 22a, punto 4): on a Mac
/// the keys of that keyboard, on Windows the text of WPF letter by letter.
/// </summary>
public sealed partial class MainWindowTests
{
    private const string VersionTipWindows = "Clic: usar sólo esta · Ctrl+clic: sumarla como segunda versión";

    /// <summary>The help of every control of the window that has one, written as text.</summary>
    private static List<(Control Control, string Tip)> TipsOf(OpenWindow open) =>
        open.Window.GetLogicalDescendants().OfType<Control>().Concat(open.Window.GetVisualDescendants().OfType<Control>())
            .Distinct()
            .Select(c => (Control: c, Tip: ToolTip.GetTip(c) as string))
            .Where(t => t.Tip is { Length: > 0 })
            .Select(t => (t.Control, t.Tip!))
            .ToList();

    [AvaloniaFact]
    public void On_the_Mac_the_helps_say_cmd_where_Windows_says_Ctrl()
    {
        using var open = new OpenWindow(mac: true);
        OpenBibleBox(open);
        var tips = TipsOf(open).Select(t => t.Tip).ToList();

        Assert.Contains(tips, t => t.EndsWith("\nClic: usar sólo esta · ⌘+clic: sumarla como segunda versión", StringComparison.Ordinal));
        Assert.Contains("Buscar en canciones, versículos y medios a la vez (⌘K)", tips);
        Assert.Contains(tips, t => t.StartsWith("Tamaño de las diapositivas. También: ⌘ + rueda del mouse", StringComparison.Ordinal));
        Assert.Contains(tips, t => t.Contains("Muestra el logo a pantalla completa (tecla ⌘3). Ahora está elegido:", StringComparison.Ordinal));
        Assert.Contains(tips, t => t.Contains("Esc borra.", StringComparison.Ordinal) && t.Contains("↓ o ⌘G la siguiente · ↑ o ⌘⇧G la anterior"));
        var windowsWords = tips.Where(t => new[] { "Ctrl", "Windows", "Supr", "Explorador" }.Any(w => t.Contains(w, StringComparison.Ordinal))).ToList();
        Assert.True(windowsWords.Count == 0, "Ayudas de la Mac con palabras de Windows:\n" + string.Join("\n", windowsWords));
    }

    [AvaloniaFact]
    public void On_Windows_the_helps_are_the_ones_of_WPF_letter_by_letter()
    {
        using var open = new OpenWindow();
        OpenBibleBox(open);
        var tips = TipsOf(open).Select(t => t.Tip).ToList();

        Assert.Contains(tips, t => t.EndsWith("\n" + VersionTipWindows, StringComparison.Ordinal));
        Assert.Contains("Buscar en canciones, versículos y medios a la vez (Ctrl+K)", tips);
        Assert.Contains("Pantalla en negro (tecla F1): tapa todo (letra y fondo) sin apagar la salida.", tips);
        Assert.Contains(tips, t => t.StartsWith("Tamaño de las diapositivas. También: Ctrl + rueda del mouse", StringComparison.Ordinal));
        Assert.Contains(tips, t => t.Contains("↓ o F3 la siguiente · ↑ la anterior · Esc borra.", StringComparison.Ordinal));
        Assert.Contains("Clic: ver sin proyectar · doble clic: proyectar · arrastrar: cambiar el orden · Supr: quitar", tips);
    }

    /// <summary>The help of a version in a list with a format (name, then the line): the format reaches the screen whole.</summary>
    [AvaloniaTheory]
    [InlineData(false, "Ctrl+clic")]
    [InlineData(true, "⌘+clic")]
    public void The_help_of_a_version_with_its_name_keeps_the_name_and_says_the_right_key(bool mac, string key)
    {
        using var open = new OpenWindow(mac: mac);
        OpenBibleBox(open);

        var named = TipsOf(open).Select(t => t.Tip).Where(t => t.Contains('\n') && t.Contains("sumarla como segunda versión")).ToList();

        // The row of the open list (a name, a new line and the text) is made only when the list is open.
        Assert.All(named, t => Assert.Contains(key, t));
        Assert.All(named, t => Assert.DoesNotContain("{", t));
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_volume_and_the_restart_of_the_sound_say_the_sound_of_their_own_system(bool mac)
    {
        // The volume is in the controls of the video: with one playing.
        using var open = new OpenWindow(video: true, mac: mac);
        var system = mac ? PlatformSystem.Mac : PlatformSystem.Windows;
        var tips = TipsOf(open).Select(t => t.Tip).ToList();

        Assert.Contains(SystemTexts.ProgramVolume(system), tips);
        Assert.Contains(SystemTexts.RestartSound(system), tips);
        Assert.Equal(mac, tips.Any(t => t.Contains("de la Mac")));
        Assert.Equal(!mac, tips.Any(t => t.Contains("de Windows")));
    }
}
