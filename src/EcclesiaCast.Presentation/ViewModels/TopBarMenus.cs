using System.Windows.Input;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>What a row of a drop-down menu is: something to choose, a group title or a line.</summary>
public enum MenuRowKind
{
    Item,
    Title,
    Separator,
}

/// <summary>
/// One row of a menu that is built when it opens. Each window turns the rows
/// into its own menu: a ticked row when <see cref="Checkable"/>, a dimmed bold
/// row for a <see cref="MenuRowKind.Title"/>. A row does what its
/// <see cref="Command"/> says, or else what <see cref="Click"/> does.
/// <see cref="ToolTip"/>, when there is one, is shown over the row. A row with
/// <see cref="Rows"/> opens them as a submenu. <see cref="OnTop"/> puts the
/// «goes on top of everything» icon after the header, and <see cref="IsName"/>
/// says the header is a name somebody typed: its <c>_</c> has to be seen, not
/// taken for the key that chooses the row. <see cref="Gesture"/> is the key
/// the row has by itself, shown after its words as Windows says it («Supr»);
/// each window writes it as its keyboard does.
/// </summary>
public sealed record MenuRow(
    MenuRowKind Kind,
    string Header = "",
    bool Checkable = false,
    bool IsChecked = false,
    bool IsEnabled = true,
    ICommand? Command = null,
    object? CommandParameter = null,
    Action? Click = null,
    string? ToolTip = null,
    IReadOnlyList<MenuRow>? Rows = null,
    bool OnTop = false,
    bool IsName = false,
    string? Gesture = null,
    Core.Media.MediaItem? Media = null)
{
    public static MenuRow Separator { get; } = new(MenuRowKind.Separator);

    public static MenuRow Title(string text) => new(MenuRowKind.Title, text, IsEnabled: false);
}

/// <summary>
/// The menus under the two ▾ of the top bar, as rows: which there are, which
/// one is ticked and the group titles. Both windows build their menu from
/// these rows when the ▾ is pressed.
/// </summary>
public static class TopBarMenus
{
    /// <summary>One row per logo (the active one ticked), then the way into the manager.</summary>
    public static IReadOnlyList<MenuRow> Logos(MainViewModel vm)
    {
        var rows = new List<MenuRow>();
        foreach (var logo in vm.Logos)
        {
            rows.Add(new MenuRow(MenuRowKind.Item, logo.Name, Checkable: true,
                IsChecked: logo.Id == vm.SelectedLogo?.Id,
                Command: vm.SelectLogoCommand, CommandParameter: logo));
        }

        if (vm.Logos.Count == 0)
            rows.Add(new MenuRow(MenuRowKind.Item, Textos.Menu_Logos_Ninguno, IsEnabled: false));

        rows.Add(MenuRow.Separator);
        rows.Add(new MenuRow(MenuRowKind.Item, Textos.Menu_Logos_Administrar, Command: vm.OpenLogosCommand));
        return rows;
    }

    /// <summary>
    /// The stage layouts (the one in use ticked) and their editor, the screens
    /// the stage can go to (the chosen one ticked) and the timer back to zero.
    /// </summary>
    public static IReadOnlyList<MenuRow> Stage(MainViewModel vm)
    {
        var rows = new List<MenuRow> { MenuRow.Title(Textos.Menu_Escenario_Titulo) };
        foreach (var layout in vm.StageLayouts)
        {
            rows.Add(new MenuRow(MenuRowKind.Item, FactoryNames.Name(FactoryKind.Stage, layout.Name), Checkable: true,
                IsChecked: ReferenceEquals(layout, vm.ActiveStageLayout),
                Click: () => vm.SelectStageLayoutCommand.Execute(layout)));
        }

        rows.Add(new MenuRow(MenuRowKind.Item, Textos.Menu_Escenario_Editar, Command: vm.EditStageCommand));

        rows.Add(MenuRow.Separator);
        rows.Add(MenuRow.Title(Textos.Menu_Escenario_Pantalla));
        foreach (var display in vm.StageDisplays)
        {
            rows.Add(new MenuRow(MenuRowKind.Item, display.Label, Checkable: true,
                IsChecked: display.Info.DeviceName == vm.SelectedStageDisplay?.Info.DeviceName,
                Click: () => vm.SelectedStageDisplay = display));
        }

        rows.Add(MenuRow.Separator);
        rows.Add(new MenuRow(MenuRowKind.Item, Textos.Menu_Escenario_Cronometro, Command: vm.ResetStageTimerCommand));
        return rows;
    }
}
