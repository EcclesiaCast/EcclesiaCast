using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>The media properties and the rule of a tab behind <see cref="IMediaInspector"/>.</summary>
public sealed class AvaloniaMediaInspector(IColorPicker colorPicker, IShell shell) : IMediaInspector
{
    /// <summary>
    /// <paramref name="tabBrightness"/> is for the colour fields, which this
    /// window does not have yet: the media keeps the colour it has.
    /// </summary>
    public bool Edit(MediaItem item, IReadOnlyList<string> categories, IReadOnlyList<MediaItem> library,
        Func<string, int> tabBrightness)
    {
        var window = new MediaInspectorWindow(
            new MediaInspectorViewModel(item, categories, library, colorPicker, shell));
        Modal.Run(window);
        return window.Accepted;
    }

    public MediaTabRule? EditTabRule(string tab, MediaTabRule current, ref bool presentation, ref bool stream)
    {
        var window = new MediaTabRuleWindow(tab, current, presentation, stream);
        Modal.Run(window);
        if (!window.Accepted)
            return null;

        presentation = window.Presentation;
        stream = window.Stream;
        return window.Rule;
    }
}
