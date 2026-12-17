using System.Globalization;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace EcclesiaCast.App;

/// <summary>
/// The width of the list of media tabs, changed by dragging its border
/// (pedido de Alexis en la 1.6.1-prueba.11). It stays saved; a double click
/// on the border goes back to the usual width.
/// </summary>
public partial class MainWindow
{
    private const string MediaTabsWidthKey = "layout.media.tabs.width";
    private const double MediaTabsDefaultWidth = 118;
    private const double MediaTabsMinWidth = 70;
    private const double MediaTabsMaxWidth = 360;

    private static double ClampMediaTabsWidth(double width) =>
        Math.Clamp(width, MediaTabsMinWidth, MediaTabsMaxWidth);

    private void RestoreMediaTabsWidth()
    {
        if (ReadDouble(MediaTabsWidthKey) is { } width and > 0)
            MediaTabsPanel.Width = ClampMediaTabsWidth(width);
    }

    private void MediaTabsSplitter_DragDelta(object sender, DragDeltaEventArgs e) =>
        MediaTabsPanel.Width = ClampMediaTabsWidth(MediaTabsPanel.Width + e.HorizontalChange);

    private void MediaTabsSplitter_DragCompleted(object sender, DragCompletedEventArgs e) =>
        _settings?.Set(MediaTabsWidthKey, MediaTabsPanel.Width.ToString("0", CultureInfo.InvariantCulture));

    private void MediaTabsSplitter_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        MediaTabsPanel.Width = MediaTabsDefaultWidth;
        _settings?.Set(MediaTabsWidthKey, string.Empty);
        e.Handled = true;
    }
}
