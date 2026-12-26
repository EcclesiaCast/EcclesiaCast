using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.Strings;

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
            rows.Add(new MenuRow(MenuRowKind.Item, Textos.Placas_Menu_TusLogos, IsEnabled: false));
            foreach (var (name, path) in logos)
            {
                rows.Add(new MenuRow(MenuRowKind.Item, (NamePlateMedia.IsVideo(path) ? "🎞 " : "🖼 ") + name,
                    Click: () => vm.UseNamePlateImage(path), ToolTip: path, IsName: true));
            }

            rows.Add(MenuRow.Separator);
        }

        rows.Add(new MenuRow(MenuRowKind.Item, Textos.Placas_Menu_OtraImagen,
            Command: vm.ChooseNamePlateFileCommand));
        return rows;
    }

    /// <summary>
    /// The menu of a saved plate in the list (right click): show it, edit it
    /// and move it a place up or down. WPF writes the same four in its XAML.
    /// </summary>
    public static IReadOnlyList<MenuRow> Saved(MainViewModel vm, NamePlate plate) =>
    [
        new(MenuRowKind.Item, Textos.Placas_Menu_Mostrar, Command: vm.ShowSavedNamePlateCommand, CommandParameter: plate),
        new(MenuRowKind.Item, Textos.Placas_Menu_Editar, Command: vm.EditSavedNamePlateCommand, CommandParameter: plate),
        MenuRow.Separator,
        new(MenuRowKind.Item, Textos.Placas_Menu_Subir, Command: vm.MoveSavedNamePlateUpCommand, CommandParameter: plate),
        new(MenuRowKind.Item, Textos.Placas_Menu_Bajar, Command: vm.MoveSavedNamePlateDownCommand, CommandParameter: plate),
    ];
}
