namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// The menus of the library panel, as rows (see <see cref="MenuRow"/>): both
/// windows build theirs from these.
/// </summary>
public static class LibraryMenus
{
    /// <summary>
    /// Every way of getting a song into the library behind the one ➕: writing
    /// it, finding it online, bringing a whole ProPresenter library or loose
    /// files. They used to be two buttons, and the operator had to guess which
    /// of them held the one they wanted.
    /// </summary>
    public static IReadOnlyList<MenuRow> AddSong(MainViewModel vm) =>
    [
        new MenuRow(MenuRowKind.Item, "Crear desde cero", Command: vm.NewSongCommand,
            ToolTip: "Una canción nueva en blanco, para escribir la letra"),
        MenuRow.Separator,
        new MenuRow(MenuRowKind.Item, "Buscar en internet…", Command: vm.SearchSongsOnlineCommand,
            ToolTip: "Por nombre, artista o una frase de la letra, en musica.com y lrclib.net"),
        MenuRow.Separator,
        new MenuRow(MenuRowKind.Item, "Traer de otro programa…", Command: vm.ImportFromOtherProgramCommand,
            ToolTip: "ProPresenter o EasyWorship: busca solo dónde están instaladas sus bibliotecas y las trae enteras"),
        new MenuRow(MenuRowKind.Item, "Importar archivo (.txt, .pro)…", Command: vm.ImportSongsCommand,
            ToolTip: "Elegir archivos sueltos de texto o de ProPresenter"),
    ];
}
