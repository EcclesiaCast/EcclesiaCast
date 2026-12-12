using EcclesiaCast.Core.Ui;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// Ayuda → «Tutoriales ▸» as rows (see <see cref="MenuRow"/>): both windows
/// fill it when Ayuda opens, so a file dropped in the folder shows up at once.
/// </summary>
public static class TutorialMenus
{
    public static IReadOnlyList<MenuRow> Rows(MainViewModel vm, Action<Tutorial> start)
    {
        ArgumentNullException.ThrowIfNull(vm);
        ArgumentNullException.ThrowIfNull(start);
        return [.. vm.LoadTutorials().Select(tutorial =>
        {
            var (title, summary) = vm.CardOfTutorial(tutorial);
            return new MenuRow(MenuRowKind.Item, $"{tutorial.Icon}  {title}", ToolTip: summary,
                Click: () => start(tutorial), IsName: true);
        })];
    }
}
