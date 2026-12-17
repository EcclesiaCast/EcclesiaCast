using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Songs;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// «Copiar formato» and «Pegar formato» on a sermon's slides: the look of one
/// goes to others of the same kind (a title to a title, a verse to a verse),
/// and their words stay.
/// </summary>
public sealed partial class MainViewModel
{
    [RelayCommand]
    private void CopySlideFormat(SlideItemViewModel? item)
    {
        if (SectionOf(item) is not { } section)
            return;

        SlideFormatClipboard.Copy(section.Label, section.GetOverride());
        StatusText = string.Format(Textos.Formato_Copiado, section.Label);
    }

    /// <summary>The copied format can go on this slide: there is one, and it is of the same kind.</summary>
    public bool CanPasteFormatOn(SlideItemViewModel? item) =>
        SectionOf(item) is { } section && SlideFormatClipboard.FitsOn(section.Label);

    [RelayCommand]
    private void PasteSlideFormat(SlideItemViewModel? item)
    {
        if (SectionOf(item) is { } section)
            PasteFormat([section]);
    }

    /// <summary>The copied format on every slide of the sermon of its kind.</summary>
    [RelayCommand]
    private void PasteSlideFormatToKind(SlideItemViewModel? item)
    {
        if (SelectedSong is not { } song || SlideFormatClipboard.Current is not { } copied)
            return;
        PasteFormat(song.Sections.Where(s => SlideFormats.SameKind(copied.Label, s.Label)).ToList());
    }

    private void PasteFormat(IReadOnlyList<SongSection> sections)
    {
        if (SelectedSong is not { } song || SlideFormatClipboard.Current is not { } copied)
        {
            StatusText = Textos.Formato_PrimeroCopia;
            return;
        }

        var fitting = sections.Where(s => SlideFormats.SameKind(copied.Label, s.Label)).ToList();
        if (fitting.Count == 0)
        {
            StatusText = string.Format(Textos.Formato_OtroTipo, copied.Label);
            return;
        }

        var before = SongSnapshot.Of(song);
        foreach (var section in fitting)
            section.SetOverride(SlideFormats.CopyFormat(copied.Format, section.GetOverride()));

        RememberSongChange(before, Textos.Formato_Deshacer);
        NoteAction(string.Format(Textos.Formato_GuardarSermon, song.Title));
        var saved = _songs.Save(song);
        ReloadSongKeepingPlace(saved.Id);
        StatusText = fitting.Count == 1
            ? Textos.Formato_Pegado
            : string.Format(Textos.Formato_PegadoEnVarias, fitting.Count, copied.Label);
    }
}
