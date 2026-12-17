using System.Windows.Input;
using EcclesiaCast.Presentation.Strings;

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
        // The search by a line of the lyrics needs the browser that comes with
        // the web engine (Feature.WebPanel): where there is none (the Mac),
        // it is not promised, as its window does not (PhraseSearchPromised).
        new MenuRow(MenuRowKind.Item, "Buscar en internet…", Command: vm.SearchSongsOnlineCommand,
            ToolTip: vm.HasWebPanel
                ? "Por nombre, artista o una frase de la letra, en musica.com y lrclib.net"
                : "Por nombre o artista, en musica.com y lrclib.net"),
        MenuRow.Separator,
        new MenuRow(MenuRowKind.Item, "Traer de otro programa…", Command: vm.ImportFromOtherProgramCommand,
            ToolTip: "ProPresenter o EasyWorship: busca solo dónde están instaladas sus bibliotecas y las trae enteras"),
        new MenuRow(MenuRowKind.Item, Textos.Canciones_Agregar_PowerPoint, Command: vm.ImportFromPowerPointCommand,
            ToolTip: Textos.Canciones_Agregar_PowerPointAyuda),
        new MenuRow(MenuRowKind.Item, "Importar archivo (.txt, .pro)…", Command: vm.ImportSongsCommand,
            ToolTip: "Elegir archivos sueltos de texto o de ProPresenter"),
    ];

    /// <summary>
    /// «🖼 Fondo» over the slides of a song: use the background on the screen as
    /// the song's own, take it away, or choose one of the library. Choosing one
    /// from the media bar is a right click on its card.
    /// </summary>
    /// <param name="pickFill">
    /// «Color o degradé…» (tanda R): opens the window that picks a colour or a
    /// gradient. Null where there is no such window yet (the Mac): the row is left out.
    /// </param>
    public static IReadOnlyList<MenuRow> SongBackground(MainViewModel vm, Action? pickFill = null) =>
        OwnBackground(
            vm.UseCurrentBackgroundForSongCommand,
            "La imagen o el video que se ve ahora pasa a ser el fondo de esta canción",
            vm.RemoveSongBackgroundCommand,
            vm.SongHasOwnBackground,
            BackgroundChoices(vm, vm.UseMediaAsSongBackgroundCommand),
            pickFill);

    /// <summary>The same for the button «🖼 Biblia: …» over the verses.</summary>
    public static IReadOnlyList<MenuRow> BibleBackground(MainViewModel vm, Action? pickFill = null) =>
        OwnBackground(
            vm.UseCurrentBackgroundForBibleCommand,
            "La imagen o el video que se ve ahora pasa a ser el fondo de la Biblia",
            vm.RemoveBibleBackgroundCommand,
            vm.BibleHasOwnBackground,
            BackgroundChoices(vm, vm.UseMediaAsBibleBackgroundCommand),
            pickFill);

    /// <summary>The most backgrounds a tab lists in its submenu.</summary>
    public const int BackgroundsPerTab = 60;

    /// <summary>
    /// «Elegir un fondo de la biblioteca»: a submenu per tab with its
    /// backgrounds, each one picks it with <paramref name="pick"/>. What goes on
    /// top of everything carries the same icon as its tab: the tab's row when
    /// the whole tab does, otherwise each media that does on its own.
    /// </summary>
    public static MenuRow BackgroundChoices(MainViewModel vm, ICommand pick)
    {
        var tabs = vm.BackgroundChoicesByTab()
            .Select(tab => new MenuRow(MenuRowKind.Item, tab.Tab, OnTop: tab.TabOnTop, IsName: true,
                Rows: tab.Items.Take(BackgroundsPerTab)
                    .Select(item => new MenuRow(MenuRowKind.Item, item.Media.Name,
                        Command: pick, CommandParameter: item.Media,
                        OnTop: item.OnTop && !tab.TabOnTop, IsName: true))
                    .ToList()))
            .ToList();

        return tabs.Count == 0
            ? new MenuRow(MenuRowKind.Item, "No hay fondos en la biblioteca todavía (Fondos → Bajar más fondos…)",
                IsEnabled: false)
            : new MenuRow(MenuRowKind.Item, "Elegir un fondo de la biblioteca", Rows: tabs);
    }

    private static IReadOnlyList<MenuRow> OwnBackground(
        ICommand useCurrent, string useCurrentTip, ICommand remove, bool hasOwn, MenuRow choices, Action? pickFill)
    {
        var rows = new List<MenuRow>
        {
            new(MenuRowKind.Item, "Usar el fondo que está en pantalla", Command: useCurrent, ToolTip: useCurrentTip),
        };
        if (pickFill is not null)
            rows.Add(new MenuRow(MenuRowKind.Item, Textos.Fondo_ColorODegrade, Click: pickFill,
                ToolTip: Textos.Fondo_ColorODegradeAyuda));
        rows.Add(new MenuRow(MenuRowKind.Item, "Quitar el fondo propio", Command: remove, IsEnabled: hasOwn));
        rows.Add(MenuRow.Separator);
        rows.Add(choices);
        return rows;
    }
}
