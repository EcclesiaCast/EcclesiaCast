using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcclesiaCast.Core.Presentation;
using EcclesiaCast.Presentation.Strings;

namespace EcclesiaCast.Presentation.ViewModels;

/// <summary>
/// The «Placas» tab (GitHub #37): name plates, the «lower thirds» that say who
/// is speaking or singing. Each plate shown is kept in a list, so the next
/// Sunday the pastor's or the worship leader's is one double click away. The
/// list keeps the order the operator gives it.
/// </summary>
public sealed partial class MainViewModel
{
    private const string NamePlateAutoHideKey = "nameplates.autohide";
    private const string NamePlateAllStreamOnlyKey = "nameplates.allstreamonly";

    /// <summary>Seconds after which a plate goes by itself, by the index of the list in the tab (0: it stays).</summary>
    private static readonly int[] NamePlateAutoHideSeconds = [0, 5, 10, 15];

    /// <summary>The plates the church keeps ready, in its own order; a new one goes in at the top.</summary>
    public ObservableCollection<NamePlate> SavedNamePlates { get; } = [];

    /// <summary>First line of the plate: the name.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewNamePlate))]
    private string _namePlateName = string.Empty;

    /// <summary>Second line, optional: the role or what they do («Predicación», «Alabanza»).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewNamePlate))]
    private string _namePlateRole = string.Empty;

    /// <summary>The saved plate the ✏ opened: showing or saving changes it where it is. Null when writing a new one.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditingNamePlate), nameof(EditingNamePlateLabel))]
    private NamePlate? _editingNamePlate;

    public bool IsEditingNamePlate => EditingNamePlate is not null;

    public string EditingNamePlateLabel => EditingNamePlate is { } plate
        ? string.Format(Textos.Placas_Editando_Aviso, plate)
        : string.Empty;

    /// <summary>The plate being written is seen only on the stream (OBS); it is saved with it.</summary>
    [ObservableProperty]
    private bool _namePlateStreamOnly;

    /// <summary>Every plate is seen only on the stream, whatever each one says.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChooseNamePlateStreamOnly))]
    private bool _allNamePlatesStreamOnly;

    public bool CanChooseNamePlateStreamOnly => !AllNamePlatesStreamOnly;

    /// <summary>What the plate on the screen says of itself, without «todas»: that one can change while it is up.</summary>
    private bool _shownPlateStreamOnly;

    /// <summary>The small third line of some designs; empty, the style's own.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewNamePlate))]
    private string _namePlateTag = string.Empty;

    /// <summary>What the QR code of the «Redes con QR» design opens.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewNamePlate), nameof(CanUseNamePlateImage), nameof(NamePlateImageLabel))]
    private string _namePlateLink = string.Empty;

    /// <summary>The chosen style draws the small line: its field shows.</summary>
    public bool NamePlateUsesTag => NamePlateStyleSettings.Find(NamePlateStyleName).Design
        is NamePlateDesign.PhotoCard or NamePlateDesign.Message or NamePlateDesign.Social;

    public bool NamePlateUsesLink => NamePlateStyleSettings.Find(NamePlateStyleName).Design == NamePlateDesign.Social;

    /// <summary>A plate with a QR code takes no picture, and one with a picture no QR code.</summary>
    public bool CanUseNamePlateImage => NamePlateHasImage || !NamePlateUsesLink || string.IsNullOrWhiteSpace(NamePlateLink);

    public bool CanUseNamePlateLink => !NamePlateHasImage;

    /// <summary>The size of the plate being written, in percent of its style's.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewNamePlate))]
    private int _namePlateSize = 100;

    /// <summary>
    /// What the preview of the tab draws: the plate being written, or an example
    /// while the name and the role are empty.
    /// </summary>
    public NamePlate PreviewNamePlate
    {
        get
        {
            var plate = WrittenNamePlate()
                ?? new NamePlate("Juan Pérez", // no se traduce (nombre de ejemplo)
                    Textos.Placas_Ejemplo_Cargo, NamePlateImagePath, NamePlateImageSide == 1, NamePlateStyleName)
                {
                    Tag = NamePlateTag.Trim(),
                    Link = NamePlateLink.Trim(),
                    Size = NamePlateSize,
                };
            return plate with { Style = NamePlateStyleSettings.Find(plate.StyleName) };
        }
    }

    /// <summary>The picture or short video beside the words; null for words only.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NamePlateImageLabel), nameof(NamePlateHasImage), nameof(PreviewNamePlate))]
    [NotifyPropertyChangedFor(nameof(CanUseNamePlateImage), nameof(CanUseNamePlateLink))]
    private string? _namePlateImagePath;

    public bool NamePlateHasImage => !string.IsNullOrWhiteSpace(NamePlateImagePath);

    /// <summary>«logo.png», «🎞 intro.mp4» or «Sin imagen», beside the «Elegir…» button.</summary>
    public string NamePlateImageLabel => NamePlateImagePath is { Length: > 0 } path
        ? GifImporter.IsConverted(path) ? Textos.Placas_Imagen_Gif
        : (NamePlateMedia.IsVideo(path) ? "🎞 " : "🖼 ") + EcclesiaCast.Core.IO.PortablePath.FileName(path)
        : CanUseNamePlateImage ? Textos.Placas_SinImagen : Textos.Placas_ConQrSinImagen;

    /// <summary>0: the picture on the left of the words; 1: on the right.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NamePlateImageSideLabel), nameof(PreviewNamePlate))]
    private int _namePlateImageSide;

    /// <summary>The small button beside «Elegir…»: which side the picture goes, one click switches it.</summary>
    public string NamePlateImageSideLabel => NamePlateImageSide == 1 ? "◨" : "◧";

    [RelayCommand]
    private void ToggleNamePlateImageSide() => NamePlateImageSide = NamePlateImageSide == 1 ? 0 : 1;

    /// <summary>The names of the church's styles, for the list in the tab.</summary>
    public ObservableCollection<string> NamePlateStyleNames { get; } = [];

    /// <summary>The style of the plate being written (its look, its movement, where it is seen).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NamePlateUsesTag), nameof(NamePlateUsesLink), nameof(PreviewNamePlate))]
    [NotifyPropertyChangedFor(nameof(CanUseNamePlateImage), nameof(NamePlateImageLabel))]
    private string _namePlateStyleName = NamePlateStyle.Classic.Name;

    private void LoadNamePlateStyleNames()
    {
        var keep = NamePlateStyleName;
        NamePlateStyleNames.Clear();
        foreach (var style in NamePlateStyleSettings.Current)
            NamePlateStyleNames.Add(style.Name);
        NamePlateStyleName = NamePlateStyleSettings.Find(keep).Name;
        OnPropertyChanged(nameof(NamePlateUsesTag));
        OnPropertyChanged(nameof(NamePlateUsesLink));
        OnPropertyChanged(nameof(CanUseNamePlateImage));
        OnPropertyChanged(nameof(NamePlateImageLabel));
        OnPropertyChanged(nameof(PreviewNamePlate));
    }

    private void FillNamePlateFields(NamePlate plate)
    {
        NamePlateStreamOnly = plate.StreamOnly;
        NamePlateName = plate.Name;
        NamePlateRole = plate.Role;
        NamePlateTag = plate.Tag;
        NamePlateLink = plate.Link;
        NamePlateSize = plate.Size;
        NamePlateImagePath = plate.ImagePath;
        NamePlateImageSide = plate.ImageRight ? 1 : 0;
        NamePlateStyleName = NamePlateStyleSettings.Find(plate.StyleName).Name;
    }

    /// <summary>
    /// «✏ Diseñar…»: the window with every option of the styles. It opens on
    /// the style chosen in the tab, and leaves chosen the one closed on.
    /// </summary>
    [RelayCommand]
    private void DesignNamePlateStyles()
    {
        var sample = WrittenNamePlate()
            ?? new NamePlate("Juan Pérez", // no se traduce (nombre de ejemplo)
                Textos.Placas_Ejemplo_Cargo, NamePlateImagePath, NamePlateImageSide == 1, NamePlateStyleName)
            {
                Tag = NamePlateTag.Trim(),
                Link = NamePlateLink.Trim(),
            };
        // The designer shows the style itself, not this plate's own size.
        sample = sample with { Size = 100 };
        if (_namePlateDesigner.Design(sample) is not { } design)
            return;

        NamePlateStyleSettings.Set(design.Styles);
        NamePlateStyleName = design.ChosenStyle;

        // A plate on the screen takes its style's new look at once.
        if (_presentation.NamePlate is { } shown)
            _presentation.ShowNamePlate(shown with { Style = NamePlateStyleSettings.Find(shown.StyleName) });
        StatusText = string.Format(Textos.Placas_Estado_EstilosGuardados, NamePlateStyleName);
    }

    /// <summary>The logos of the library that are a picture or a video: the first choices for a plate.</summary>
    public IReadOnlyList<(string Name, string Path)> NamePlateLogoChoices() =>
        _logos.GetAll()
            .Where(l => !string.IsNullOrWhiteSpace(l.Path) && NamePlateMedia.CanCarry(l.Path) && System.IO.File.Exists(l.Path))
            .Select(l => (l.Name, l.Path!))
            .ToList();

    /// <summary>A logo or a file chosen for the plate (from the «Elegir…» menu).</summary>
    public void UseNamePlateImage(string? path)
    {
        if (path is not null && !NamePlateMedia.CanCarry(path))
        {
            StatusText = Textos.Placas_Estado_TipoImagen;
            return;
        }

        // An animated GIF would stand still as a picture: it is made into a
        // looping video first (a few seconds), as the library does with GIFs.
        if (path is not null
            && System.IO.Path.GetExtension(path).Equals(".gif", StringComparison.OrdinalIgnoreCase)
            && System.IO.File.Exists(path) && EcclesiaCast.Core.Media.GifFile.IsAnimated(path)
            && GifImporter.IsAvailable)
        {
            _ = UseNamePlateGifAsync(path);
            return;
        }

        NamePlateImagePath = path;
        if (path is not null)
            StatusText = string.Format(Textos.Placas_Estado_Llevara, System.IO.Path.GetFileName(path));
    }

    private async Task UseNamePlateGifAsync(string gif)
    {
        var name = System.IO.Path.GetFileName(gif);
        StatusText = string.Format(Textos.Placas_Estado_PreparandoGif, name);
        var video = await GifImporter.ConvertAsync(gif);
        NamePlateImagePath = video ?? gif;
        StatusText = video is null
            ? string.Format(Textos.Placas_Estado_GifQuieto, name)
            : string.Format(Textos.Placas_Estado_GifEnMovimiento, name);
    }

    /// <summary>«Otra imagen o video…»: a file from the computer.</summary>
    [RelayCommand]
    private void ChooseNamePlateFile()
    {
        var filter = NamePlateMedia.DialogFilter.Split('|');
        var file = _dialogs.OpenFile(new OpenFileRequest(
            Textos.Placas_Estado_ElegirImagen, [new FileFilter(filter[0], filter[1].Split(';'))]));
        if (file is not null)
            UseNamePlateImage(file);
    }

    [RelayCommand]
    private void ClearNamePlateImage() => NamePlateImagePath = null;

    /// <summary>0: stays until «Quitar»; 1, 2, 3: goes by itself after 5, 10 or 15 seconds.</summary>
    [ObservableProperty]
    private int _namePlateAutoHide;

    /// <summary>A plate is on the screen: the «Mostrar» button lights up.</summary>
    [ObservableProperty]
    private bool _isNamePlateActive;

    private IUiTimer _namePlateTimer = null!;

    private void LoadNamePlates()
    {
        LoadNamePlateStyleNames();
        NamePlateStyleSettings.Changed += OnNamePlateStylesChanged;

        foreach (var plate in NamePlateList.Parse(_settings.Get(NamePlateList.SettingKey)))
            SavedNamePlates.Add(plate);

        MoveStreamOnlyFromStylesToPlates();

        // The fields, not the properties: the setters would write the settings back.
#pragma warning disable MVVMTK0034
        _allNamePlatesStreamOnly = _settings.Get(NamePlateAllStreamOnlyKey) == "1";

        _namePlateAutoHide = int.TryParse(_settings.Get(NamePlateAutoHideKey), out var index)
            ? Math.Clamp(index, 0, NamePlateAutoHideSeconds.Length - 1)
            : 2; // 10 seconds, about what a lower third usually lasts
#pragma warning restore MVVMTK0034

        // The interval is set each time a plate goes up, from the list in the tab.
        _namePlateTimer = _timers.Create(TimeSpan.FromSeconds(10));
        _namePlateTimer.Tick += (_, _) =>
        {
            _namePlateTimer.Stop();
            _presentation.HideNamePlate();
        };
        _presentation.Changed += (_, _) =>
        {
            IsNamePlateActive = _presentation.NamePlate is not null;
            if (!IsNamePlateActive)
                _namePlateTimer.Stop();
        };
    }

    partial void OnNamePlateAutoHideChanged(int value) =>
        _settings.Set(NamePlateAutoHideKey, value.ToString());

    /// <summary>
    /// Up to 1.5.0 the style said «sólo en la transmisión»; now each plate does.
    /// The saved plates of such a style are marked, and the styles are saved
    /// again without it, so this happens once. It reads the styles from the
    /// settings itself: <see cref="NamePlateStyleSettings"/> is loaded after
    /// this view model is built.
    /// </summary>
    private void MoveStreamOnlyFromStylesToPlates()
    {
        var json = _settings.Get(NamePlateStyleList.SettingKey);
        var streamOnly = NamePlateStyleList.StreamOnlyNames(json);
        if (streamOnly.Count == 0)
            return;

        var styles = NamePlateStyleList.Parse(json);
        SetSavedNamePlates(SavedNamePlates
            .Select(p => streamOnly.Contains(NamePlateStyleList.Find(styles, p.StyleName).Name, StringComparer.CurrentCultureIgnoreCase)
                ? p with { StreamOnly = true }
                : p)
            .ToList());
        _settings.Set(NamePlateStyleList.SettingKey, NamePlateStyleList.ToSetting(styles));
    }

    partial void OnAllNamePlatesStreamOnlyChanged(bool value)
    {
        _settings.Set(NamePlateAllStreamOnlyKey, value ? "1" : "0");

        // A plate on the screen follows the box at once.
        if (_presentation.NamePlate is { } shown)
            _presentation.ShowNamePlate(shown with { StreamOnly = value || _shownPlateStreamOnly });
    }

    private NamePlate? WrittenNamePlate() => NamePlate.Clean(
        NamePlateName, NamePlateRole, NamePlateImagePath, NamePlateImageSide == 1, NamePlateStyleName, NamePlateStreamOnly,
        NamePlateTag, NamePlateLink, NamePlateSize);

    /// <summary>«Mostrar»: the plate written in the two lines goes on the screen (and into the list).</summary>
    [RelayCommand]
    private void ShowNamePlate()
    {
        if (WrittenNamePlate() is not { } plate)
        {
            StatusText = Textos.Placas_Estado_EscribiMostrar;
            return;
        }

        if (!PutNamePlate(plate))
            return;

        KeepNamePlate(plate, EditingNamePlate);
        if (EditingNamePlate is not null)
            EditingNamePlate = plate;
    }

    /// <summary>
    /// «Guardar»: the plate goes into the list without being shown, and the
    /// fields are cleared, ready for the next one.
    /// </summary>
    [RelayCommand]
    private void SaveNamePlate()
    {
        if (WrittenNamePlate() is not { } plate)
        {
            StatusText = Textos.Placas_Estado_EscribiGuardar;
            return;
        }

        KeepNamePlate(plate, EditingNamePlate);
        EmptyNamePlateFields();
        StatusText = string.Format(Textos.Placas_Estado_Guardada, plate);
    }

    /// <summary>«Limpiar»: empties what is written; the saved plates stay as they are.</summary>
    [RelayCommand]
    private void ClearNamePlateFields()
    {
        EmptyNamePlateFields();
        StatusText = Textos.Placas_CamposLimpios;
    }

    private void EmptyNamePlateFields()
    {
        EditingNamePlate = null;
        NamePlateName = string.Empty;
        NamePlateRole = string.Empty;
        NamePlateTag = string.Empty;
        NamePlateLink = string.Empty;
        NamePlateSize = 100;
        NamePlateImagePath = null;
        NamePlateStreamOnly = false;
    }

    /// <summary>The ✏ of a plate in the list: into the fields, to change it.</summary>
    [RelayCommand]
    private void EditSavedNamePlate(NamePlate? plate)
    {
        if (plate is null)
            return;

        FillNamePlateFields(plate);
        EditingNamePlate = plate;
        StatusText = string.Format(Textos.Placas_Editando, plate);
    }

    /// <summary>Double click on a plate of the list: straight to the screen, without touching what is written.</summary>
    [RelayCommand]
    private void ShowSavedNamePlate(NamePlate? plate)
    {
        if (plate is not null)
            PutNamePlate(plate);
    }

    /// <summary>Drag and drop, or «Subir» and «Bajar»: the plate goes to that place of the list.</summary>
    public void MoveSavedNamePlate(NamePlate plate, int index) =>
        SetSavedNamePlates(NamePlateList.Moving(SavedNamePlates.ToList(), plate, index));

    [RelayCommand]
    private void MoveSavedNamePlateUp(NamePlate? plate)
    {
        if (plate is not null)
            MoveSavedNamePlate(plate, SavedNamePlates.IndexOf(plate) - 1);
    }

    [RelayCommand]
    private void MoveSavedNamePlateDown(NamePlate? plate)
    {
        if (plate is not null)
            MoveSavedNamePlate(plate, SavedNamePlates.IndexOf(plate) + 1);
    }

    private bool PutNamePlate(NamePlate plate)
    {
        if (SelectedDisplay is null)
        {
            StatusText = Textos.Proyeccion_SinPantalla;
            return false;
        }

        NoteAction(string.Format(Textos.Placas_Accion, plate));
        // The style goes along by name in the list, and whole to the screen.
        var style = NamePlateStyleSettings.Find(plate.StyleName);
        _shownPlateStreamOnly = plate.StreamOnly;
        var streamOnly = plate.StreamOnly || AllNamePlatesStreamOnly;
        _presentation.ShowNamePlate(plate with { Style = style, StreamOnly = streamOnly });
        ShowOutputWindow();
        IsProjecting = true;

        var seconds = NamePlateAutoHideSeconds[Math.Clamp(NamePlateAutoHide, 0, NamePlateAutoHideSeconds.Length - 1)];
        _namePlateTimer.Stop();
        if (seconds > 0)
        {
            _namePlateTimer.Interval = TimeSpan.FromSeconds(seconds);
            _namePlateTimer.Start();
        }

        var where = streamOnly ? Textos.Placas_SoloTransmision : Textos.Placas_EnPantalla;
        StatusText = seconds > 0
            ? string.Format(Textos.Placas_Estado_SeVaSola, where, plate, seconds)
            : string.Format(Textos.Placas_Estado_Quitar, where, plate);
        return true;
    }

    [RelayCommand]
    private void HideNamePlate()
    {
        _namePlateTimer.Stop();
        _presentation.HideNamePlate();
        StatusText = Textos.Placas_Estado_Retirada;
    }

    /// <summary>The 🗑 of a plate in the list.</summary>
    [RelayCommand]
    private void RemoveSavedNamePlate(NamePlate? plate)
    {
        if (plate is null)
            return;

        if (Equals(plate, EditingNamePlate))
            EditingNamePlate = null;
        SetSavedNamePlates(NamePlateList.Removing(SavedNamePlates.ToList(), plate));
        StatusText = string.Format(Textos.Placas_Estado_Borrada, plate);
    }

    private void KeepNamePlate(NamePlate plate, NamePlate? replacing) =>
        SetSavedNamePlates(NamePlateList.Saving(SavedNamePlates.ToList(), plate, replacing));

    private void SetSavedNamePlates(IReadOnlyList<NamePlate> plates)
    {
        _settings.Set(NamePlateList.SettingKey, NamePlateList.ToSetting(plates));
        SavedNamePlates.Clear();
        foreach (var plate in plates)
            SavedNamePlates.Add(plate);
    }
}
