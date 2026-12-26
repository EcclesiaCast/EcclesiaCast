using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Core.Songs;
using EcclesiaCast.Presentation.Strings;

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
            return [new MenuRow(MenuRowKind.Item, Textos.Diapositivas_Menu_Propiedades, Command: vm.InspectMediaCommand, CommandParameter: page)];

        if (slide.Verses is { } verses)
            return Verse(vm, slide, verses.Chapter, verses.Numbers);

        // The cards that jump to the previous or next chapter have none.
        if (slide.SectionId == 0)
            return [];

        return vm.SelectedSong is { IsSermon: true } ? Sermon(vm, slide) : Song(vm, slide);
    }

    /// <summary>
    /// The formats a new slide of a sermon can take (after <paramref name="after"/>,
    /// or at the end): «➕ Diapositiva» over a sermon and «Nueva diapositiva
    /// después de esta». «Versículos de la Biblia…» is one of them: it asks for the passage.
    /// </summary>
    public static IReadOnlyList<MenuRow> SermonFormats(MainViewModel vm, SlideItemViewModel? after) =>
        [.. SermonSlides.Formats.Select(f => new MenuRow(MenuRowKind.Item, f.Name, Click: () => vm.NewSermonSlide(f.Format, after)))];

    /// <summary>Right click on a sermon's slide: the formats for a new one, and its points as plates.</summary>
    private static IReadOnlyList<MenuRow> Sermon(MainViewModel vm, SlideItemViewModel slide)
    {
        MenuRow Row(string header, System.Windows.Input.ICommand command) =>
            new(MenuRowKind.Item, header, Command: command, CommandParameter: slide);

        var rows = new List<MenuRow>
        {
            Row(Textos.Diapositivas_Sermon_Editar, vm.EditSongDesignCommand),
            Row(Textos.Diapositivas_Sermon_EdicionRapida, vm.QuickEditSlideCommand),
            new(MenuRowKind.Item, Textos.Diapositivas_Sermon_Diseno, Command: vm.DesignSermonForCommand, CommandParameter: vm.SelectedSong),
            new(MenuRowKind.Item, Textos.Diapositivas_Sermon_Retocar, Command: vm.ThemeSermonForCommand, CommandParameter: vm.SelectedSong),
        };

        var points = Bullets.Points(slide.Slide.MainText);
        if (points.Count > 0)
        {
            rows.Add(new MenuRow(MenuRowKind.Item, Textos.Diapositivas_Sermon_SepararPunto,
                Rows: [.. points.Select(point => new MenuRow(MenuRowKind.Item, point,
                    Click: () => vm.SeparatePointAsTitle(slide, point), IsName: true))]));
        }

        rows.Add(OwnBackground(vm, slide));

        // The format goes only to a slide of the same kind: a title to a title, a verse to a verse.
        rows.Add(MenuRow.Separator);
        rows.Add(Row(Textos.Diapositivas_Sermon_CopiarFormato, vm.CopySlideFormatCommand));
        var fits = vm.CanPasteFormatOn(slide);
        var kind = SlideFormatClipboard.KindName;
        rows.Add(new MenuRow(MenuRowKind.Item,
            kind is null ? Textos.Diapositivas_Sermon_PegarFormato
            : fits ? string.Format(Textos.Diapositivas_Sermon_PegarFormatoDe, kind)
            : string.Format(Textos.Diapositivas_Sermon_PegarFormatoEsDe, kind),
            Command: vm.PasteSlideFormatCommand, CommandParameter: slide, IsEnabled: fits, IsName: true));
        if (kind is not null)
        {
            rows.Add(new MenuRow(MenuRowKind.Item, string.Format(Textos.Diapositivas_Sermon_PegarFormatoEnTodas, kind),
                Command: vm.PasteSlideFormatToKindCommand, CommandParameter: slide, IsName: true));
        }

        rows.Add(MenuRow.Separator);
        rows.Add(Row(Textos.Texto_Copiar, vm.CopySlideCommand));
        rows.Add(Row(Textos.Texto_Pegar, vm.PasteSlideCommand));
        rows.Add(Row(Textos.Biblioteca_Sermones_MenuDuplicar, vm.DuplicateSlideCommand));
        rows.Add(new MenuRow(MenuRowKind.Item, Textos.Diapositivas_Sermon_Nueva, Rows: SermonFormats(vm, slide)));
        rows.Add(MenuRow.Separator);
        rows.Add(Row(Textos.Biblioteca_Sermones_MenuEliminar, vm.DeleteSlideCommand));
        return rows;
    }

    /// <summary>
    /// A verse: add it to the playlist, or add everything from the verse on
    /// screen (or marked as next) up to this one («Juan 8:5-10»).
    /// </summary>
    private static IReadOnlyList<MenuRow> Verse(MainViewModel vm, SlideItemViewModel slide, int chapter, string numbers)
    {
        var rows = new List<MenuRow>
        {
            new(MenuRowKind.Item, string.Format(Textos.Diapositivas_Menu_AgregarVersiculo, chapter, numbers),
                Command: vm.AddVerseSlideToPlaylistCommand, CommandParameter: slide),
        };

        if (vm.RangeFromLive(slide) is var (first, last))
        {
            rows.Add(new MenuRow(MenuRowKind.Item, string.Format(Textos.Diapositivas_Menu_AgregarPasaje, chapter, first, last),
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
            Row(Textos.Diapositivas_Menu_EditarDiseno, vm.EditSongDesignCommand),
            Row(Textos.Diapositivas_Menu_EdicionRapida, vm.QuickEditSlideCommand),
            Row(Textos.Diapositivas_Menu_TextoPlano, vm.EditSongAsTextCommand),
            new MenuRow(MenuRowKind.Item, Textos.Diapositivas_Menu_Tema, Command: vm.EditSongThemeCommand),
            OwnBackground(vm, slide),
            MenuRow.Separator,
            Row(Textos.Texto_Copiar, vm.CopySlideCommand),
            Row(Textos.Texto_Pegar, vm.PasteSlideCommand),
            Row(Textos.Biblioteca_Sermones_MenuDuplicar, vm.DuplicateSlideCommand),
            Row(Textos.Diapositivas_Menu_NuevaDespues, vm.NewSlideCommand),
            MenuRow.Separator,
            Row(Textos.Biblioteca_Sermones_MenuEliminar, vm.DeleteSlideCommand),
        ];
    }

    /// <summary>
    /// «Fondo de esta diapositiva» (asked for on 20/12/2026, as in Holyrics):
    /// a background of the slide's own, which goes on by itself as it goes live.
    /// </summary>
    private static MenuRow OwnBackground(MainViewModel vm, SlideItemViewModel slide)
    {
        var own = vm.SlideBackgroundOf(slide);
        var rows = new List<MenuRow>
        {
            new(MenuRowKind.Item, Textos.FondoDiapositiva_Menu_UsarElDePantalla,
                Command: vm.UseCurrentBackgroundForSlideCommand, CommandParameter: slide),
            LibraryMenus.BackgroundChoices(vm, new RelayCommand<MediaItem?>(media => vm.SetSlideBackground(slide, media))),
            MenuRow.Separator,
        };
        if (vm.HasSlidesOfSameKind(slide))
        {
            rows.Add(new MenuRow(MenuRowKind.Item,
                string.Format(
                    own is null ? Textos.FondoDiapositiva_Menu_QuitarDeTodas : Textos.FondoDiapositiva_Menu_PonerEnTodas,
                    slide.Label.Trim()),
                Command: vm.SlideBackgroundToSameKindCommand, CommandParameter: slide, IsName: true));
        }

        rows.Add(new MenuRow(MenuRowKind.Item, Textos.FondoDiapositiva_Menu_Quitar,
            Command: vm.RemoveSlideBackgroundCommand, CommandParameter: slide, IsEnabled: own is not null));

        return new MenuRow(MenuRowKind.Item,
            own is null ? Textos.FondoDiapositiva_Menu : string.Format(Textos.FondoDiapositiva_Menu_Con, own.Name),
            ToolTip: Textos.FondoDiapositiva_Menu_Ayuda, Rows: rows, IsName: true);
    }
}
