using CommunityToolkit.Mvvm.ComponentModel;

namespace EcclesiaCast.App.ViewModels;

/// <summary>
/// La Biblia en su propia sección (tanda 10, issue #52, «como Holyrics»):
/// with the Bible tab open the left panel gets wide, for the books, chapters
/// and verses, and the middle shows the chapter to be read, one column per
/// version, instead of the small cards. Same clicks as the cards: a verse is
/// projected (or marked, with «Ver antes de proyectar») the same way.
/// </summary>
public sealed partial class MainViewModel
{
    private const string BibleSectionKey = "bible.section";

    /// <summary>On unless the operator turned it off (Ver menu or the 📖 button).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBibleReading))]
    private bool _isBibleSection = true;

    partial void OnIsBibleSectionChanged(bool value) => _settings.Set(BibleSectionKey, value ? "1" : "0");

    partial void OnIsBibleOpenChanged(bool value) => OnPropertyChanged(nameof(IsBibleReading));

    /// <summary>The middle shows the chapter as text to read (verses in it, and the section on).</summary>
    public bool IsBibleReading => IsBibleSection && IsBibleOpen;

    /// <summary>Over the first column of the reading: the version projected as main text.</summary>
    [ObservableProperty]
    private string _bibleReadingPrimaryName = string.Empty;

    /// <summary>Over the second column; empty with only one version (and the column is not shown).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBibleReadingSecondary))]
    private string _bibleReadingSecondaryName = string.Empty;

    public bool HasBibleReadingSecondary => BibleReadingSecondaryName.Length > 0;

    /// <summary>The 📖 Lectura / ▦ Tarjetas button over the verses, and Ver → «La Biblia en su propia sección».</summary>
    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void ToggleBibleSection() => IsBibleSection = !IsBibleSection;

    private void LoadBibleSection() => IsBibleSection = _settings.Get(BibleSectionKey) != "0";

    /// <summary>The column titles follow the verses in the middle: the versions they were read in.</summary>
    private void UpdateBibleReadingNames()
    {
        var hasSecond = Slides.Any(s => !string.IsNullOrWhiteSpace(s.Slide.SecondaryText));
        BibleReadingPrimaryName = PrimaryVersion is { } first ? $"{first.Abbreviation} · {first.Name}" : string.Empty;
        BibleReadingSecondaryName = hasSecond && SecondaryVersion is { } second
            ? $"{second.Abbreviation} · {second.Name}"
            : string.Empty;
    }
}
