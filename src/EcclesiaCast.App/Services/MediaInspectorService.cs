using EcclesiaCast.App.Views;
using EcclesiaCast.Core.Media;

namespace EcclesiaCast.App.Services;

public sealed class MediaInspectorService : IMediaInspector
{
    public bool Edit(MediaItem item, IReadOnlyList<string> categories, IReadOnlyList<MediaItem> library,
        Func<string, int> tabBrightness)
    {
        var window = new MediaInspectorWindow(item, categories, library, tabBrightness)
        {
            Owner = System.Windows.Application.Current.MainWindow,
        };
        return window.ShowDialog() == true && window.Saved;
    }

    public MediaTabRule? EditTabRule(string tab, MediaTabRule current, ref bool presentation, ref bool stream)
    {
        var window = new MediaTabRuleWindow(tab, current, presentation, stream)
        {
            Owner = System.Windows.Application.Current.MainWindow,
        };
        if (window.ShowDialog() != true)
            return null;

        presentation = window.Presentation;
        stream = window.Stream;
        return window.Rule;
    }
}
