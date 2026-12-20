using System.Globalization;
using Avalonia.Input;
using EcclesiaCast.Presentation.Services;

namespace EcclesiaCast.Desktop.Controls;

/// <summary>
/// The width of the list of media tabs, changed by dragging its border. It
/// stays saved; a double click on the border goes back to the usual width
/// (the WPF window's MainWindow.MediaTabsWidth).
/// </summary>
public sealed partial class MediaBar
{
    private const string TabsWidthKey = "layout.media.tabs.width";
    private const double TabsDefaultWidth = 118;
    private const double TabsMinWidth = 70;
    private const double TabsMaxWidth = 360;

    private MainWindowSettings? _layoutSettings;

    /// <summary>Puts the tabs as wide as they were left, and keeps what is dragged from now on.</summary>
    public void AttachTabsWidth(MainWindowSettings settings)
    {
        _layoutSettings = settings;
        if (double.TryParse(settings.Get(TabsWidthKey), NumberStyles.Float, CultureInfo.InvariantCulture, out var width)
            && width > 0)
            MediaTabsPanel.Width = Math.Clamp(width, TabsMinWidth, TabsMaxWidth);
    }

    private void AttachTabsSplitter()
    {
        // The distance is from where the border is drawn, so it goes on top of the width
        // drawn: two moves before the next drawing would otherwise count twice.
        MediaTabsSplitter.DragDelta += (_, e) =>
            MediaTabsPanel.Width = Math.Clamp(MediaTabsPanel.Bounds.Width + e.Vector.X, TabsMinWidth, TabsMaxWidth);
        MediaTabsSplitter.DragCompleted += (_, _) => SaveTabsWidth();
        // The thumb keeps the press for itself, so no DoubleTapped ever comes: the second press is counted here.
        MediaTabsSplitter.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (e.ClickCount != 2)
                return;

            MediaTabsPanel.Width = TabsDefaultWidth;
            SaveTabsWidth();
        }, handledEventsToo: true);
    }

    /// <summary>Empty for the usual width, so it follows it if it ever changes.</summary>
    private void SaveTabsWidth() =>
        _layoutSettings?.Set(TabsWidthKey, MediaTabsPanel.Width == TabsDefaultWidth
            ? string.Empty
            : MediaTabsPanel.Width.ToString("0", CultureInfo.InvariantCulture));
}
