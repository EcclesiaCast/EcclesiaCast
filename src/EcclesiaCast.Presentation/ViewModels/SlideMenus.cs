namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// The right click menu of a card of the slide grid, as rows (see
/// <see cref="MenuRow"/>): which one a card gets depends on what it is, and
/// both windows build theirs from these.
/// </summary>
public static class SlideMenus
{
    /// <summary>The rows of the menu of <paramref name="slide"/>; none for a card without a menu.</summary>
    public static IReadOnlyList<MenuRow> Card(MainViewModel vm, SlideItemViewModel slide)
    {
        // A page of a presentation has no text to edit: only its properties.
        if (slide.Page is { } page)
            return [new MenuRow(MenuRowKind.Item, "Propiedades…", Command: vm.InspectMediaCommand, CommandParameter: page)];

        if (slide.Verses is { } verses)
            return Verse(vm, slide, verses.Chapter, verses.Numbers);

        // The cards that jump to the previous or next chapter have none.
        return slide.SectionId == 0 ? [] : Song(vm, slide);
    }

    /// <summary>
    /// A verse: add it to the playlist, or add everything from the verse on
    /// screen (or marked as next) up to this one («Juan 8:5-10»).
    /// </summary>
    private static IReadOnlyList<MenuRow> Verse(MainViewModel vm, SlideItemViewModel slide, int chapter, string numbers)
    {
        var rows = new List<MenuRow>
        {
            new(MenuRowKind.Item, $"Agregar {chapter}:{numbers} a la playlist",
                Command: vm.AddVerseSlideToPlaylistCommand, CommandParameter: slide),
        };

        if (vm.RangeFromLive(slide) is var (first, last))
        {
            rows.Add(new MenuRow(MenuRowKind.Item, $"Agregar {chapter}:{first}-{last} a la playlist",
                Command: vm.AddRangeToSlideToPlaylistCommand, CommandParameter: slide));
        }

        return rows;
    }

    private static IReadOnlyList<MenuRow> Song(MainViewModel vm, SlideItemViewModel slide)
    {
        MenuRow Row(string header, System.Windows.Input.ICommand command) =>
            new(MenuRowKind.Item, header, Command: command, CommandParameter: slide);

        return
        [
            Row("Editar canción (diseño)", vm.EditSongDesignCommand),
            Row("Edición rápida (solo texto)", vm.QuickEditSlideCommand),
            Row("Editar como texto plano (canción)", vm.EditSongAsTextCommand),
            new MenuRow(MenuRowKind.Item, "Tema de esta canción…", Command: vm.EditSongThemeCommand),
            MenuRow.Separator,
            Row("Copiar", vm.CopySlideCommand),
            Row("Pegar", vm.PasteSlideCommand),
            Row("Duplicar", vm.DuplicateSlideCommand),
            Row("Nueva diapositiva después de esta…", vm.NewSlideCommand),
            MenuRow.Separator,
            Row("Eliminar", vm.DeleteSlideCommand),
        ];
    }
}
