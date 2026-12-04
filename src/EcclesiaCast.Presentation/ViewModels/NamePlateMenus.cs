using EcclesiaCast.Core.Presentation;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// The menu under «Elegir…» of a name plate's image, as rows (see
/// <see cref="MenuRow"/>): both windows build their menu from them when the
/// button is pressed (WPF's ChooseNamePlateImage_Click, before).
/// </summary>
public static class NamePlateMenus
{
    /// <summary>
    /// The logos of the library that are a picture or a video first, under
    /// their title; then any picture or video from the computer.
    /// </summary>
    public static IReadOnlyList<MenuRow> Image(MainViewModel vm)
    {
        var rows = new List<MenuRow>();

        var logos = vm.NamePlateLogoChoices();
        if (logos.Count > 0)
        {
            rows.Add(new MenuRow(MenuRowKind.Item, "Tus logos", IsEnabled: false));
            foreach (var (name, path) in logos)
            {
                rows.Add(new MenuRow(MenuRowKind.Item, (NamePlateMedia.IsVideo(path) ? "🎞 " : "🖼 ") + name,
                    Click: () => vm.UseNamePlateImage(path), ToolTip: path, IsName: true));
            }

            rows.Add(MenuRow.Separator);
        }

        rows.Add(new MenuRow(MenuRowKind.Item, "Otra imagen o video de la computadora…",
            Command: vm.ChooseNamePlateFileCommand));
        return rows;
    }
}
