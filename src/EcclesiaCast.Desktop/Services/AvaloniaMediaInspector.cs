using EcclesiaCast.Core.Media;
using EcclesiaCast.Desktop.Views;
using EcclesiaCast.Presentation.Services;
using EcclesiaCast.Presentation.ViewModels;

namespace EcclesiaCast.Desktop.Services;

/// <summary>The media properties and the rule of a tab behind <see cref="IMediaInspector"/>.</summary>
public sealed class AvaloniaMediaInspector(IColorPicker colorPicker, IShell shell) : IMediaInspector
{
    public bool Edit(MediaItem item, IReadOnlyList<string> categories, IReadOnlyList<MediaItem> library)
    {
        var window = new MediaInspectorWindow(
            new MediaInspectorViewModel(item, categories, library, colorPicker, shell));
        Modal.Run(window);
        return window.Accepted;
    }

    /// <remarks>The Mac's window does not offer «📡 sale en la transmisión» yet: <paramref name="stream"/> stays as it was.</remarks>
    public MediaTabRule? EditTabRule(string tab, MediaTabRule current, ref bool presentation, ref bool stream)
    {
        var window = new MediaTabRuleWindow(tab, current, presentation);
        Modal.Run(window);
        if (!window.Accepted)
            return null;

        presentation = window.Presentation;
        return window.Rule;
    }
}
